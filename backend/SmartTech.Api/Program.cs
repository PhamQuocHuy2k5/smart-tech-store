using SmartTech.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder=WebApplication.CreateBuilder(args.Length>0 && args[0]=="--create-admin" ? Array.Empty<string>() : args);
var jwtKey=builder.Configuration["Jwt:Key"] ?? "";
if(Encoding.UTF8.GetByteCount(jwtKey)<32) throw new InvalidOperationException("Set Jwt:Key in user-secrets or environment, minimum 32 UTF-8 bytes.");
builder.Services.AddDbContext<StoreDb>(o=>o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
 o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer=builder.Configuration["Jwt:Issuer"],ValidateAudience=true,ValidAudience=builder.Configuration["Jwt:Audience"],ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),ValidateLifetime=true,ClockSkew=TimeSpan.FromSeconds(30)};
});
builder.Services.AddAuthorization(o=>o.AddPolicy("AdminOnly",p=>p.RequireRole("Admin")));
// Only local development may use the alternate 127.0.0.1 Vite origin. Keep production origin explicit.
var allowedOrigins=builder.Environment.IsDevelopment()
 ? new[]{builder.Configuration["Cors:Origin"]??"http://localhost:5173","http://127.0.0.1:5173"}.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
 : new[]{builder.Configuration["Cors:Origin"]??"http://localhost:5173"};
builder.Services.AddCors(o=>o.AddDefaultPolicy(p=>p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddHttpClient("llm", c=>{c.BaseAddress=new Uri(builder.Configuration["LLM:BaseUrl"]??"https://api.openai.com/");c.Timeout=TimeSpan.FromSeconds(25);});
builder.Services.AddHttpClient("ai", c=>{c.BaseAddress=new Uri(builder.Configuration["AI:BaseUrl"]??"http://localhost:8000");c.Timeout=TimeSpan.FromSeconds(60);c.DefaultRequestHeaders.Add("X-Internal-Key",builder.Configuration["AI:InternalKey"]??"");});
builder.Services.AddHostedService<EngagementWorker>();builder.Services.AddRateLimiter(o=>o.AddFixedWindowLimiter("auth",p=>{p.PermitLimit=8;p.Window=TimeSpan.FromMinutes(1);p.QueueLimit=0;}));
builder.Services.AddEndpointsApiExplorer();builder.Services.AddSwaggerGen();
var app=builder.Build();app.UseCors();app.UseRateLimiter();app.UseAuthentication();app.UseAuthorization();if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}
// Liveness reports process health only; readiness verifies the required SQL Server dependency.
// No connection strings, exception messages or secrets are returned to the caller.
app.MapGet("/api/health",()=>Results.Ok(new {status="ok",service="smart-tech-api"}));
app.MapGet("/api/health/ready",async (StoreDb db,CancellationToken cancellationToken)=>{
 try{
  var connected=await db.Database.CanConnectAsync(cancellationToken);
  return connected
   ? (IResult)Results.Ok(new {status="ready",database="connected"})
   : Results.Json(new {status="not_ready",database="unavailable"},statusCode:503);
 }catch(OperationCanceledException) when(cancellationToken.IsCancellationRequested){throw;}
 catch(Exception){return Results.Json(new {status="not_ready",database="unavailable"},statusCode:503);}
});
static int U(ClaimsPrincipal p)=>int.Parse(p.FindFirstValue(ClaimTypes.NameIdentifier)!);
static object V(ProductVariant v)=>new {v.Id,v.SKU,v.Label,v.Price,available=(v.Inventory==null?0:v.Inventory.OnHand-v.Inventory.Reserved)};
static object P(Product p)=>new {p.Id,p.Name,p.Slug,p.Brand,p.Description,p.ImageUrl,category=p.Category?.Name,variants=p.Variants.Where(v=>v.Active).Select(V)};
static string Token(AppUser u,IConfiguration c){var claims=new[]{new Claim(ClaimTypes.NameIdentifier,u.Id.ToString()),new Claim(ClaimTypes.Email,u.Email),new Claim(ClaimTypes.Role,u.Role)};var creds=new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(c["Jwt:Key"]!)),SecurityAlgorithms.HmacSha256);return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(c["Jwt:Issuer"],c["Jwt:Audience"],claims,expires:DateTime.UtcNow.AddHours(8),signingCredentials:creds));}
app.MapPost("/api/auth/register",async(RegisterReq r,StoreDb db,IConfiguration c)=>{
 if(string.IsNullOrWhiteSpace(r.Name)||!System.Net.Mail.MailAddress.TryCreate(r.Email,out _)||r.Password.Length<10)return Results.BadRequest(new {error="Invalid name, email or password (<10 characters)"});
 var email=r.Email.Trim().ToLowerInvariant();if(await db.Users.AnyAsync(u=>u.Email==email))return Results.Conflict(new {error="Email already registered"});
 var u=new AppUser{Email=email,Name=r.Name.Trim(),PasswordHash=BCrypt.Net.BCrypt.HashPassword(r.Password)};db.Users.Add(u);await db.SaveChangesAsync();return Results.Ok(new {token=Token(u,c),user=new{u.Id,u.Name,u.Email,u.Role}});
}).RequireRateLimiting("auth");
app.MapPost("/api/auth/login",async(LoginReq r,StoreDb db,IConfiguration c)=>{var u=await db.Users.FirstOrDefaultAsync(u=>u.Email==r.Email.Trim().ToLower());if(u==null||!BCrypt.Net.BCrypt.Verify(r.Password,u.PasswordHash))return Results.Unauthorized();return Results.Ok(new{token=Token(u,c),user=new{u.Id,u.Name,u.Email,u.Role}});}).RequireRateLimiting("auth");
app.MapGet("/api/me",async(ClaimsPrincipal user,StoreDb db)=>{var u=await db.Users.FindAsync(U(user));return Results.Ok(new{u!.Id,u.Name,u.Email,u.Role,u.MarketingOptIn});}).RequireAuthorization();
app.MapGet("/api/categories",async(StoreDb db)=>await db.Categories.OrderBy(c=>c.Name).ToListAsync());
app.MapGet("/api/products",async(string? q,int? category,string? brand,string? sort,StoreDb db)=>{
 var query=db.Products.AsNoTracking().Include(p=>p.Category).Include(p=>p.Variants).ThenInclude(v=>v.Inventory).Where(p=>p.Active);
 if(!string.IsNullOrWhiteSpace(q))query=query.Where(p=>p.Name.Contains(q)||p.Brand.Contains(q)||p.Description.Contains(q)||p.Category!.Name.Contains(q));
 if(category.HasValue)query=query.Where(p=>p.CategoryId==category);
 if(!string.IsNullOrWhiteSpace(brand))query=query.Where(p=>p.Brand==brand);
 query=sort switch {"name"=>query.OrderBy(p=>p.Name),"brand"=>query.OrderBy(p=>p.Brand).ThenBy(p=>p.Name),_=>query.OrderBy(p=>p.Id)};
 // The public catalog contains 250 entries; avoid silently truncating it to 150.
 return Results.Ok((await query.Take(500).ToListAsync()).Select(P));
});
app.MapGet("/api/products/{slug}",async(string slug,StoreDb db)=>{var p=await db.Products.AsNoTracking().Include(x=>x.Category).Include(x=>x.Variants).ThenInclude(v=>v.Inventory).FirstOrDefaultAsync(p=>p.Slug==slug&&p.Active);return p==null?Results.NotFound():Results.Ok(P(p));});
app.MapGet("/api/cart",async(ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);var items=await db.CartItems.Where(i=>i.UserId==userId).Include(i=>i.Variant).ThenInclude(v=>v!.Product).Include(i=>i.Variant).ThenInclude(v=>v!.Inventory).ToListAsync();return Results.Ok(items.Select(i=>new {i.Id,i.VariantId,i.Quantity,name=i.Variant!.Product!.Name,label=i.Variant.Label,price=i.Variant.Price,available=i.Variant.Inventory!.OnHand-i.Variant.Inventory.Reserved,imageUrl=i.Variant.Product.ImageUrl}));}).RequireAuthorization();
app.MapPost("/api/cart/items",async(CartReq r,ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);if(r.Quantity<1||r.Quantity>20)return Results.BadRequest(new{error="Invalid quantity"});var v=await db.Variants.Include(v=>v.Inventory).FirstOrDefaultAsync(v=>v.Id==r.VariantId&&v.Active);if(v==null)return Results.NotFound();if(v.Price<=0)return Results.Conflict(new{error="Product price is awaiting merchant confirmation"});var item=await db.CartItems.FirstOrDefaultAsync(c=>c.UserId==userId&&c.VariantId==r.VariantId);var total=(item?.Quantity??0)+r.Quantity;if(total>v.Inventory!.OnHand-v.Inventory.Reserved)return Results.Conflict(new{error="Insufficient available stock"});if(item==null)db.CartItems.Add(new CartItem{UserId=U(user),VariantId=v.Id,Quantity=total});else{item.Quantity=total;item.UpdatedAt=DateTime.UtcNow;}await db.SaveChangesAsync();return Results.Ok(new{quantity=total});}).RequireAuthorization();
app.MapDelete("/api/cart/items/{id:long}",async(long id,ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);var item=await db.CartItems.FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==userId);if(item==null)return Results.NotFound();db.CartItems.Remove(item);await db.SaveChangesAsync();return Results.NoContent();}).RequireAuthorization();
app.MapPatch("/api/cart/items/{id:long}",async(long id,QtyReq r,ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);var item=await db.CartItems.Include(x=>x.Variant).ThenInclude(v=>v!.Inventory).FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==userId);if(item==null)return Results.NotFound();if(r.Quantity<1||r.Quantity>20||r.Quantity>item.Variant!.Inventory!.OnHand-item.Variant.Inventory.Reserved)return Results.BadRequest(new{error="Invalid or unavailable quantity"});item.Quantity=r.Quantity;item.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();return Results.Ok();}).RequireAuthorization();
// Checkout idempotency: client generates one UUID per checkout attempt and reuses it on retries.
// The unique (UserId, ClientRequestId) index prevents two committed orders sharing a key.
app.MapPost("/api/orders",async(OrderReq req,ClaimsPrincipal user,StoreDb db,HttpRequest http)=>{
 if(!Guid.TryParse(http.Headers["Idempotency-Key"].ToString(),out var parsedKey))
  return Results.BadRequest(new{error="Idempotency-Key UUID header required for checkout"});
 if(req.PaymentMethod!="COD")return Results.BadRequest(new{error="Only COD is enabled. Online payments require a real sandbox provider integration."});
 if(string.IsNullOrWhiteSpace(req.Recipient)||string.IsNullOrWhiteSpace(req.Phone)||string.IsNullOrWhiteSpace(req.Address))return Results.BadRequest(new{error="Recipient, phone and address are required"});
 if(req.Recipient.Length>150||req.Phone.Length>25||req.Address.Length>500)return Results.BadRequest(new{error="Shipping information is too long"});
 var requestKey=parsedKey.ToString("D");
 var customerId=U(user);
 var previous=await db.Orders.AsNoTracking().FirstOrDefaultAsync(o=>o.UserId==customerId&&o.ClientRequestId==requestKey);
 if(previous!=null){
  if(previous.PaymentMethod!=req.PaymentMethod||previous.Recipient!=req.Recipient.Trim()||previous.Phone!=req.Phone.Trim()||previous.Address!=req.Address.Trim())
   return Results.Conflict(new{error="Idempotency-Key already used with different delivery or payment details"});
  return Results.Ok(new{previous.Id,previous.Number,previous.Total,previous.Status,previous.PaymentStatus,replayed=true});
 }
 // Serializable transaction prevents concurrent oversell. Lock order is deterministic by variant ID.
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
 // Recheck under the same transaction before touching the cart/stock.
 var existing=await db.Orders.AsNoTracking().FirstOrDefaultAsync(o=>o.UserId==customerId&&o.ClientRequestId==requestKey);
 if(existing!=null){
  if(existing.PaymentMethod!=req.PaymentMethod||existing.Recipient!=req.Recipient.Trim()||existing.Phone!=req.Phone.Trim()||existing.Address!=req.Address.Trim())
   return Results.Conflict(new{error="Idempotency-Key already used with different delivery or payment details"});
  return Results.Ok(new{existing.Id,existing.Number,existing.Total,existing.Status,existing.PaymentStatus,replayed=true});
 }
 var cart=await db.CartItems.Where(c=>c.UserId==customerId).OrderBy(c=>c.VariantId).ToListAsync();if(cart.Count==0)return Results.BadRequest(new{error="Cart empty"});
 var ids=cart.Select(i=>i.VariantId).ToList();var variants=await db.Variants.Include(v=>v.Product).Include(v=>v.Inventory).Where(v=>ids.Contains(v.Id)).OrderBy(v=>v.Id).ToDictionaryAsync(v=>v.Id);
 foreach(var item in cart)if(!variants.TryGetValue(item.VariantId,out var variant)||variant.Price<=0||!variant.Active||variant.Inventory==null||item.Quantity>variant.Inventory.OnHand-variant.Inventory.Reserved){return Results.Conflict(new{error=$"Stock changed for SKU {item.VariantId}. Refresh cart."});}
 var order=new Order{UserId=customerId,ClientRequestId=requestKey,Number="STS-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),Recipient=req.Recipient.Trim(),Phone=req.Phone.Trim(),Address=req.Address.Trim(),PaymentMethod="COD"};
 foreach(var item in cart){var v=variants[item.VariantId];v.Inventory!.Reserved+=item.Quantity;order.Items.Add(new OrderItem{VariantId=v.Id,SKU=v.SKU,Name=v.Product!.Name+" "+v.Label,Quantity=item.Quantity,UnitPrice=v.Price,UnitCost=v.Cost});order.Total+=v.Price*item.Quantity;}
 db.Orders.Add(order);db.CartItems.RemoveRange(cart);await db.SaveChangesAsync();db.Notifications.Add(new Notification{UserId=U(user),Kind="Order",Title="Đặt hàng thành công",Body=$"Đơn {order.Number} đã được ghi nhận. Tổng tiền {order.Total:N0} VND. Thanh toán khi nhận hàng.",DedupKey="order:"+order.Id});await db.SaveChangesAsync();var customer=await db.Users.FindAsync(U(user));if(customer!=null){db.MailOutbox.Add(new MailOutbox{UserId=customer.Id,Recipient=customer.Email,Subject="SMART TECH STORE - Xác nhận đơn "+order.Number,Body=$"Xin chào {customer.Name},\nĐơn {order.Number} đã được ghi nhận. Tổng tiền: {order.Total:N0} VND. Hình thức: COD.\nTheo dõi đơn hàng trong tài khoản SMART TECH STORE.\nĐây là email giao dịch.",DedupKey="mail:order:"+order.Id});await db.SaveChangesAsync();}await tx.CommitAsync();return Results.Created($"/api/orders/{order.Id}",new{order.Id,order.Number,order.Total,order.Status,order.PaymentStatus});
 }).RequireAuthorization();
app.MapGet("/api/orders/my",async(ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);return await db.Orders.AsNoTracking().Where(o=>o.UserId==userId).Include(o=>o.Items).OrderByDescending(o=>o.CreatedAt).ToListAsync();}).RequireAuthorization();
// Customer self-service cancellation is limited to a confirmed ownership check and
// the AwaitingConfirmation state. Reservation release and status update are atomic.
app.MapPost("/api/orders/my/{id:long}/cancel",async(long id,ClaimsPrincipal user,StoreDb db)=>{
 var customerId=U(user);
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
 var order=await db.Orders.Include(o=>o.Items).FirstOrDefaultAsync(o=>o.Id==id&&o.UserId==customerId);
 if(order==null)return Results.NotFound(new{error="Order not found"});
 if(order.Status!="AwaitingConfirmation"||order.PaymentMethod!="COD"||order.PaymentStatus!="Pending")
  return Results.Conflict(new{error="Only pending COD orders can be cancelled online. Contact support for other cases."});
 foreach(var item in order.Items.OrderBy(i=>i.VariantId)){
  var inv=await db.Inventory.SingleOrDefaultAsync(v=>v.ProductVariantId==item.VariantId);
  if(inv==null||inv.Reserved<item.Quantity)return Results.Conflict(new{error="Inventory reservation mismatch. Contact support."});
  inv.Reserved-=item.Quantity;
 }
 order.Status="Cancelled";
 db.AuditLogs.Add(new AuditLog{ActorId=customerId,Action="CustomerCancelOrder",Reference=order.Number});
 db.Notifications.Add(new Notification{UserId=customerId,Kind="Order",Title="Đơn hàng đã hủy",Body=$"Đơn {order.Number} đã được hủy và giải phóng số lượng giữ chỗ.",DedupKey=$"order:{order.Id}:Cancelled"});
 await db.SaveChangesAsync();await tx.CommitAsync();
 return Results.Ok(new{order.Id,order.Number,order.Status});
}).RequireAuthorization();
app.MapGet("/api/notifications",async(ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);return await db.Notifications.AsNoTracking().Where(n=>n.UserId==userId).OrderByDescending(n=>n.CreatedAt).Take(30).ToListAsync();}).RequireAuthorization();
app.MapPut("/api/me/notification-preferences",async(PreferenceReq req,ClaimsPrincipal user,StoreDb db)=>{var u=await db.Users.FindAsync(U(user));if(u==null)return Results.NotFound();u.MarketingOptIn=req.MarketingOptIn;await db.SaveChangesAsync();return Results.Ok(new{u.MarketingOptIn});}).RequireAuthorization();
app.MapGet("/api/warranties",async(ClaimsPrincipal user,StoreDb db)=>{var userId=U(user);return await db.Warranties.AsNoTracking().Where(w=>w.UserId==userId).ToListAsync();}).RequireAuthorization();
// Back-office changes require Admin. Shipment is the sole stock-decrement event.
app.MapGet("/api/admin/orders",async(StoreDb db)=>await db.Orders.AsNoTracking().Include(o=>o.Items).OrderByDescending(o=>o.CreatedAt).Take(200).ToListAsync()).RequireAuthorization("AdminOnly");
app.MapPost("/api/admin/orders/{id:long}/status",async(long id,StatusReq req,ClaimsPrincipal user,StoreDb db)=>{
 if(!new[]{"Processing","Shipped","Completed","Cancelled"}.Contains(req.Status))return Results.BadRequest(new{error="Invalid status"});
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
 var order=await db.Orders.Include(o=>o.Items).FirstOrDefaultAsync(o=>o.Id==id);if(order==null)return Results.NotFound();
 var allowed=new Dictionary<string,string[]>{{"AwaitingConfirmation",new[]{"Processing","Cancelled"}},{"Processing",new[]{"Shipped","Cancelled"}},{"Shipped",new[]{"Completed"}}};
 if(!allowed.TryGetValue(order.Status,out var next)||!next.Contains(req.Status))return Results.Conflict(new{error="Illegal state transition"});
 foreach(var item in order.Items.OrderBy(i=>i.VariantId)){
  var inv=await db.Inventory.SingleAsync(v=>v.ProductVariantId==item.VariantId);
  if((req.Status=="Cancelled"||req.Status=="Shipped") && (inv.Reserved<item.Quantity || inv.OnHand<item.Quantity))
   return Results.Conflict(new{error=$"Inventory reservation mismatch for SKU {item.SKU}; no changes committed"});
  if(req.Status=="Cancelled"){inv.Reserved-=item.Quantity;}
  if(req.Status=="Shipped"){inv.Reserved-=item.Quantity;inv.OnHand-=item.Quantity;db.StockMovements.Add(new StockMovement{VariantId=item.VariantId,QuantityDelta=-item.Quantity,Type="Shipment",Reference=order.Number,ActorUserId=U(user)});}
 }
 order.Status=req.Status;
 if(req.Status=="Shipped")order.PaymentStatus=order.PaymentMethod=="COD"?"Pending":"Paid";
 if(req.Status=="Completed"){
   if(order.PaymentMethod=="COD")order.PaymentStatus="Paid";
   foreach(var item in order.Items){var date=DateTime.UtcNow.Date;var sale=await db.DailySales.FirstOrDefaultAsync(s=>s.VariantId==item.VariantId&&s.DateUtc==date);if(sale==null){sale=new DailySale{VariantId=item.VariantId,DateUtc=date};db.DailySales.Add(sale);}sale.Units+=item.Quantity;sale.Revenue+=item.UnitPrice*item.Quantity;
    var code="WTY-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();db.Warranties.Add(new Warranty{OrderItemId=item.Id,UserId=order.UserId,Code=code,StartsAt=DateTime.UtcNow,EndsAt=DateTime.UtcNow.AddMonths(12)});
    var customer=await db.Users.FindAsync(order.UserId);if(customer!=null)db.MailOutbox.Add(new MailOutbox{UserId=customer.Id,Recipient=customer.Email,Subject="SMART TECH STORE - Kích hoạt bảo hành",Body=$"Xin chào {customer.Name},\nThông tin bảo hành cho đơn {order.Number}.\nMã bảo hành: {code}\nThời hạn: 12 tháng kể từ ngày hoàn tất. Hãy đăng nhập để tra cứu chi tiết.",DedupKey="mail:warranty:"+item.Id});
   }
 }
 db.AuditLogs.Add(new AuditLog{ActorId=U(user),Action="OrderStatus:"+req.Status,Reference=order.Number});
 db.Notifications.Add(new Notification{UserId=order.UserId,Kind="Order",Title="Cập nhật đơn hàng",Body=$"Đơn {order.Number}: {req.Status}",DedupKey=$"order:{order.Id}:{req.Status}"});
 await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok(new {order.Id,order.Status,order.PaymentStatus});
}).RequireAuthorization("AdminOnly");

app.MapPost("/api/admin/categories",async(CategoryReq req,StoreDb db)=>{
 if(string.IsNullOrWhiteSpace(req.Name)||string.IsNullOrWhiteSpace(req.Slug))return Results.BadRequest(new{error="Name and slug required"});
 var slug=req.Slug.Trim().ToLowerInvariant();if(await db.Categories.AnyAsync(c=>c.Slug==slug))return Results.Conflict(new{error="Category slug already exists"});
 var category=new Category{Name=req.Name.Trim(),Slug=slug};db.Categories.Add(category);await db.SaveChangesAsync();return Results.Created($"/api/categories/{category.Id}",category);
}).RequireAuthorization("AdminOnly");
app.MapPost("/api/admin/products",async(ProductCreateReq req,StoreDb db)=>{
 if(string.IsNullOrWhiteSpace(req.Name)||string.IsNullOrWhiteSpace(req.Slug)||string.IsNullOrWhiteSpace(req.SKU)||req.Price<0||req.Cost<0||req.InitialStock<0)return Results.BadRequest(new{error="Invalid product data"});
 if(!await db.Categories.AnyAsync(c=>c.Id==req.CategoryId))return Results.BadRequest(new{error="Unknown category"});
 if(await db.Products.AnyAsync(p=>p.Slug==req.Slug)||await db.Variants.AnyAsync(v=>v.SKU==req.SKU))return Results.Conflict(new{error="Slug or SKU is duplicated"});
 var product=new Product{CategoryId=req.CategoryId,Name=req.Name.Trim(),Slug=req.Slug.Trim().ToLowerInvariant(),Brand=req.Brand.Trim(),Description=req.Description.Trim(),ImageUrl=req.ImageUrl?.Trim()??""};
 var variant=new ProductVariant{SKU=req.SKU.Trim().ToUpperInvariant(),Label=req.VariantLabel.Trim(),Price=req.Price,Cost=req.Cost,Inventory=new InventoryBalance{OnHand=req.InitialStock}};
 product.Variants.Add(variant);db.Products.Add(product);await db.SaveChangesAsync();
 if(req.InitialStock>0){db.StockMovements.Add(new StockMovement{VariantId=variant.Id,QuantityDelta=req.InitialStock,Type="OpeningStock",Reference="OPEN-"+variant.Id,ActorUserId=0});await db.SaveChangesAsync();}
 return Results.Created($"/api/products/{product.Slug}",new{product.Id,VariantId=variant.Id,variant.SKU});
}).RequireAuthorization("AdminOnly");
app.MapPut("/api/admin/products/{id:int}",async(int id,ProductUpdateReq req,StoreDb db)=>{
 var product=await db.Products.FindAsync(id);if(product==null)return Results.NotFound();if(string.IsNullOrWhiteSpace(req.Name))return Results.BadRequest();
 product.Name=req.Name.Trim();product.Description=req.Description.Trim();product.ImageUrl=req.ImageUrl?.Trim()??"";product.Active=req.Active;await db.SaveChangesAsync();return Results.Ok(new{product.Id,product.Name,product.Active});
}).RequireAuthorization("AdminOnly");
// Admin-only price approval for catalog sourced from genuine real-world product models.
// Updating prices does not create stock. Inventory receipts remain separate audited operations.
app.MapPut("/api/admin/variants/{id:int}/pricing",async(int id,VariantPricingReq req,ClaimsPrincipal user,StoreDb db)=>{
 if(req.Price<=0 || req.Cost<0 || req.Cost>req.Price)return Results.BadRequest(new{error="Confirm a positive selling price and nonnegative cost not greater than price"});
 var variant=await db.Variants.FindAsync(id);if(variant is null)return Results.NotFound();
 variant.Price=req.Price;variant.Cost=req.Cost;
 db.AuditLogs.Add(new AuditLog{ActorId=U(user),Action="ConfirmVariantPricing",Reference=variant.SKU});
 await db.SaveChangesAsync();return Results.Ok(new{variant.Id,variant.SKU,variant.Price});
}).RequireAuthorization("AdminOnly");
app.MapPost("/api/admin/products/{productId:int}/variants",async(int productId,VariantCreateReq req,StoreDb db)=>{
 if(req.Price<0||req.Cost<0||string.IsNullOrWhiteSpace(req.SKU))return Results.BadRequest();
 if(!await db.Products.AnyAsync(p=>p.Id==productId))return Results.NotFound();if(await db.Variants.AnyAsync(v=>v.SKU==req.SKU))return Results.Conflict(new{error="SKU already exists"});
 var variant=new ProductVariant{ProductId=productId,SKU=req.SKU.Trim().ToUpperInvariant(),Label=req.Label.Trim(),Price=req.Price,Cost=req.Cost,Inventory=new InventoryBalance{OnHand=0}};db.Variants.Add(variant);await db.SaveChangesAsync();return Results.Created($"/api/products/{productId}",new{variant.Id,variant.SKU});
}).RequireAuthorization("AdminOnly");
app.MapGet("/api/admin/inventory",async(StoreDb db)=>await db.Variants.AsNoTracking().Include(v=>v.Product).Include(v=>v.Inventory).OrderBy(v=>v.SKU).Select(v=>new{v.Id,v.SKU,product=v.Product!.Name,v.Label,v.Price,onHand=v.Inventory!.OnHand,reserved=v.Inventory.Reserved,available=v.Inventory.OnHand-v.Inventory.Reserved}).ToListAsync()).RequireAuthorization("AdminOnly");
app.MapPost("/api/admin/inventory/{variantId:int}/receive",async(int variantId,ReceiveReq req,ClaimsPrincipal user,StoreDb db)=>{if(req.Quantity<=0||req.Quantity>10000||string.IsNullOrWhiteSpace(req.Reference))return Results.BadRequest();await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var inv=await db.Inventory.SingleOrDefaultAsync(i=>i.ProductVariantId==variantId);if(inv==null)return Results.NotFound();if(await db.StockMovements.AnyAsync(s=>s.VariantId==variantId&&s.Reference==req.Reference&&s.Type=="Receipt"))return Results.Conflict(new{error="Reference already processed"});inv.OnHand+=req.Quantity;db.StockMovements.Add(new StockMovement{VariantId=variantId,QuantityDelta=req.Quantity,Reference=req.Reference,Type="Receipt",ActorUserId=U(user)});await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok(new{inv.OnHand,available=inv.OnHand-inv.Reserved});}).RequireAuthorization("AdminOnly");
// Read-only data quality report: all counters derive from SQL Server, never hardcoded KPI values.
app.MapGet("/api/admin/data-quality",async(StoreDb db)=>{
 var variants=await db.Variants.AsNoTracking().Select(v=>new {v.Id,v.SKU,v.Price,v.Cost,v.Active,v.ProductId,ProductActive=v.Product!.Active,HasInventory=v.Inventory!=null,OnHand=v.Inventory!=null?v.Inventory.OnHand:0,Reserved=v.Inventory!=null?v.Inventory.Reserved:0}).ToListAsync();
 var products=await db.Products.AsNoTracking().Select(p=>new{p.Id,p.Name,p.Slug,p.ImageUrl,p.CategoryId}).ToListAsync();
 var sales=await db.DailySales.AsNoTracking().Select(x=>new{x.VariantId,x.DateUtc,x.Units,x.Stockout}).ToListAsync();
 var issues=new List<object>();
 foreach(var v in variants){
  if(!v.HasInventory)issues.Add(new{severity="critical",code="MISSING_INVENTORY",sku=v.SKU,detail="SKU lacks an inventory balance"});
  if(v.OnHand<0||v.Reserved<0||v.Reserved>v.OnHand)issues.Add(new{severity="critical",code="INVALID_INVENTORY",sku=v.SKU,detail="Inventory violates OnHand/Reserved constraint"});
  if(v.Price<0||v.Cost<0)issues.Add(new{severity="critical",code="NEGATIVE_PRICE",sku=v.SKU,detail="Price or cost is negative"});
  if(v.Active&&!v.ProductActive)issues.Add(new{severity="warning",code="ORPHAN_ACTIVE_VARIANT",sku=v.SKU,detail="Active SKU belongs to inactive product"});
  if(v.Active&&v.Price==0)issues.Add(new{severity="warning",code="ZERO_PRICE",sku=v.SKU,detail="Active SKU has zero selling price"});
 }
 foreach(var p in products){
  if(string.IsNullOrWhiteSpace(p.Name)||string.IsNullOrWhiteSpace(p.Slug))issues.Add(new{severity="warning",code="INCOMPLETE_PRODUCT",sku=p.Id.ToString(),detail="Product name or slug missing"});
  if(string.IsNullOrWhiteSpace(p.ImageUrl))issues.Add(new{severity="info",code="MISSING_IMAGE",sku=p.Slug,detail="Product image not configured"});
 }
 foreach(var g in sales.GroupBy(x=>x.VariantId)){
  var weeks=g.GroupBy(x=>x.DateUtc.Date.AddDays(-((int)x.DateUtc.DayOfWeek+6)%7)).OrderBy(x=>x.Key).ToList();
  if(weeks.Count<20){issues.Add(new{severity="warning",code="INSUFFICIENT_HISTORY",sku=g.Key.ToString(),detail=$"Only {weeks.Count} weekly observations; forecast evaluation requires 20+ continuous weeks"});continue;}
  for(var i=1;i<weeks.Count;i++)if((weeks[i].Key-weeks[i-1].Key).TotalDays>7){issues.Add(new{severity="warning",code="HISTORY_GAP",sku=g.Key.ToString(),detail=$"Missing week(s) after {weeks[i-1].Key:yyyy-MM-dd}"});break;}
  if(weeks.TakeLast(4).Any(w=>w.Any(x=>x.Stockout)))issues.Add(new{severity="warning",code="RECENT_STOCKOUT",sku=g.Key.ToString(),detail="Recent stockout could invalidate lag features"});
  if(g.Any(x=>x.Units<0))issues.Add(new{severity="critical",code="NEGATIVE_SALES",sku=g.Key.ToString(),detail="Negative units in sales history"});
 }
 return Results.Ok(new{generatedAtUtc=DateTime.UtcNow,source="sql-server",totals=new{products=products.Count,skus=variants.Count,salesRecords=sales.Count,issues=issues.Count},issues});
}).RequireAuthorization("AdminOnly");
app.MapGet("/api/admin/dashboard",async(StoreDb db)=>{
 var orders=await db.Orders.AsNoTracking().ToListAsync();var complete=orders.Where(o=>o.Status=="Completed").ToList();var revenue=complete.Sum(o=>o.Total);var cost=await db.OrderItems.AsNoTracking().Where(x=>complete.Select(o=>o.Id).Contains(x.OrderId)).SumAsync(x=>x.UnitCost*x.Quantity);var low=await db.Inventory.CountAsync(i=>i.OnHand-i.Reserved<=5);return Results.Ok(new{revenue,grossProfit=revenue-cost,totalOrders=orders.Count,completed=complete.Count,lowStock=low,recent=orders.OrderByDescending(o=>o.CreatedAt).Take(8).Select(o=>new{o.Number,o.Status,o.Total,o.CreatedAt})});}).RequireAuthorization("AdminOnly");
app.MapGet("/api/admin/report.xlsx",async(StoreDb db)=>{
 using var wb=new XLWorkbook();var ws=wb.AddWorksheet("Tong quan");ws.Cell(1,1).Value="SMART TECH STORE • BÁO CÁO KINH DOANH";ws.Range(1,1,1,6).Merge();ws.Range(1,1,1,6).Style.Fill.BackgroundColor=XLColor.FromHtml("#172334");ws.Range(1,1,1,6).Style.Font.FontColor=XLColor.White;ws.Range(1,1,1,6).Style.Font.Bold=true;ws.Cell(2,1).Value="Xuất lúc (UTC)";ws.Cell(2,2).Value=DateTime.UtcNow;
 var orders=await db.Orders.AsNoTracking().Include(o=>o.Items).OrderByDescending(o=>o.CreatedAt).ToListAsync();var detail=wb.AddWorksheet("Don hang");string[] headers={"Mã đơn","Ngày UTC","Trạng thái","Thanh toán","Doanh thu VND","Giá vốn VND","Lợi nhuận gộp VND"};for(int c=0;c<headers.Length;c++)detail.Cell(1,c+1).Value=headers[c];int row=2;foreach(var o in orders){detail.Cell(row,1).Value=o.Number;detail.Cell(row,2).Value=o.CreatedAt;detail.Cell(row,3).Value=o.Status;detail.Cell(row,4).Value=o.PaymentStatus;bool valid=o.Status=="Completed";detail.Cell(row,5).Value=valid?o.Total:0;detail.Cell(row,6).Value=valid?o.Items.Sum(i=>i.UnitCost*i.Quantity):0;detail.Cell(row,7).FormulaA1=$"=E{row}-F{row}";row++;}detail.Cell(row,4).Value="TỔNG";foreach(var col in new[]{5,6,7})detail.Cell(row,col).FormulaA1=$"=SUM({(char)('A'+col-1)}2:{(char)('A'+col-1)}{row-1})";detail.Range(1,1,1,7).Style.Fill.BackgroundColor=XLColor.FromHtml("#172334");detail.Range(1,1,1,7).Style.Font.FontColor=XLColor.White;detail.Range(1,1,1,7).Style.Font.Bold=true;detail.Range(2,5,Math.Max(2,row),7).Style.NumberFormat.Format="#,##0 \"₫\"";detail.SheetView.FreezeRows(1);detail.Columns().AdjustToContents();detail.Range(1,1,Math.Max(1,row-1),7).SetAutoFilter();ws.Cell(4,1).Value="Đơn hàng";ws.Cell(4,2).Value=orders.Count;ws.Cell(5,1).Value="Doanh thu đã hoàn tất";ws.Cell(5,2).FormulaA1=$"='Don hang'!E{row}";ws.Cell(6,1).Value="Lợi nhuận gộp";ws.Cell(6,2).FormulaA1=$"='Don hang'!G{row}";ws.Columns().AdjustToContents();
 var inv=wb.AddWorksheet("Ton kho");string[] ih={"SKU","Sản phẩm","Tồn kho","Giữ chỗ","Khả dụng"};for(int c=0;c<ih.Length;c++)inv.Cell(1,c+1).Value=ih[c];int ir=2;foreach(var v in await db.Variants.AsNoTracking().Include(x=>x.Inventory).Include(x=>x.Product).ToListAsync()){inv.Cell(ir,1).Value=v.SKU;inv.Cell(ir,2).Value=v.Product!.Name;inv.Cell(ir,3).Value=v.Inventory!.OnHand;inv.Cell(ir,4).Value=v.Inventory.Reserved;inv.Cell(ir,5).FormulaA1=$"=C{ir}-D{ir}";ir++;}inv.Range(1,1,1,5).Style.Fill.BackgroundColor=XLColor.FromHtml("#172334");inv.Range(1,1,1,5).Style.Font.FontColor=XLColor.White;inv.Columns().AdjustToContents();inv.SheetView.FreezeRows(1);inv.Range(1,1,Math.Max(1,ir-1),5).SetAutoFilter();

 // Historical AI evaluations: these are saved SQL Server runs, not generated KPI examples.
 var evaluations=await db.ForecastRuns.AsNoTracking().OrderByDescending(r=>r.CreatedAt).Take(250).ToListAsync();
 var aiSheet=wb.AddWorksheet("Danh gia AI");
 string[] aiHeaders={"Model version","Thời gian UTC","Trạng thái","MAE baseline","MAE Random Forest","RMSE baseline","RMSE Random Forest","WAPE baseline (%)","WAPE Random Forest (%)","Ghi chú kiểm thử"};
 for(int i=0;i<aiHeaders.Length;i++)aiSheet.Cell(1,i+1).Value=aiHeaders[i];
 int evaluationRow=2;
 foreach(var r in evaluations){
  aiSheet.Cell(evaluationRow,1).Value=r.ModelVersion;
  aiSheet.Cell(evaluationRow,2).Value=r.CreatedAt;
  aiSheet.Cell(evaluationRow,3).Value=r.Status;
  aiSheet.Cell(evaluationRow,4).Value=r.BaselineMae;
  aiSheet.Cell(evaluationRow,5).Value=r.ModelMae;
  aiSheet.Cell(evaluationRow,6).Value=r.BaselineRmse;
  aiSheet.Cell(evaluationRow,7).Value=r.ModelRmse;
  aiSheet.Cell(evaluationRow,8).Value=r.BaselineWape;
  aiSheet.Cell(evaluationRow,9).Value=r.ModelWape;
  aiSheet.Cell(evaluationRow,10).Value=r.Notes;
  evaluationRow++;
 }
 aiSheet.Range(1,1,1,10).Style.Fill.BackgroundColor=XLColor.FromHtml("#172334");
 aiSheet.Range(1,1,1,10).Style.Font.FontColor=XLColor.White;
 aiSheet.Range(1,1,1,10).Style.Font.Bold=true;
 aiSheet.SheetView.FreezeRows(1);
 aiSheet.Range(1,1,Math.Max(1,evaluationRow-1),10).SetAutoFilter();
 aiSheet.Columns(1,9).AdjustToContents();aiSheet.Column(10).Width=68;
 aiSheet.Column(2).Style.DateFormat.Format="dd/mm/yyyy hh:mm";
 aiSheet.Range(2,4,Math.Max(2,evaluationRow),9).Style.NumberFormat.Format="0.000";
 using var ms=new MemoryStream();wb.SaveAs(ms);return Results.File(ms.ToArray(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","STS_BaoCaoKinhDoanh.xlsx");
}).RequireAuthorization("AdminOnly");
// AI runs on SQL Server historical observations. Small datasets may return an explicit insufficient-data result.
app.MapPost("/api/admin/forecast/run",async(StoreDb db,IHttpClientFactory clients)=>{
 var sales=await db.DailySales.AsNoTracking().OrderBy(x=>x.DateUtc).Select(x=>new{x.VariantId,x.DateUtc,x.Units,x.Stockout}).ToListAsync();var payload=new{observations=sales.Select(s=>new{variant_id=s.VariantId,date=s.DateUtc.ToString("yyyy-MM-dd"),units=s.Units,stockout=s.Stockout}),horizon_weeks=4};
 var client=clients.CreateClient("ai");HttpResponseMessage response;try{response=await client.PostAsJsonAsync("/internal/forecast/run",payload);}catch(HttpRequestException){return Results.Problem("AI service is offline",statusCode:503);}catch(TaskCanceledException){return Results.Problem("AI service timed out",statusCode:504);}
 var content=await response.Content.ReadAsStringAsync();if(!response.IsSuccessStatusCode)return Results.Problem(content,statusCode:(int)response.StatusCode);
 var data=JsonDocument.Parse(content).RootElement;var run=new ForecastRun{ModelVersion=data.GetProperty("model_version").GetString()!,Status="Completed",BaselineMae=data.GetProperty("baseline_mae").GetDouble(),ModelMae=data.GetProperty("model_mae").GetDouble(),BaselineRmse=data.GetProperty("baseline_rmse").GetDouble(),ModelRmse=data.GetProperty("model_rmse").GetDouble(),BaselineWape=data.GetProperty("baseline_wape").GetDouble(),ModelWape=data.GetProperty("model_wape").GetDouble(),Notes=(data.GetProperty("evaluation_protocol").GetString()??"")+" | Selected test MAE: "+data.GetProperty("selected_mae").GetDouble().ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" | "+(data.GetProperty("notes").GetString()??"")};db.ForecastRuns.Add(run);await db.SaveChangesAsync();
 foreach(var f in data.GetProperty("forecasts").EnumerateArray()){
 int variant=f.GetProperty("variant_id").GetInt32();foreach(var point in f.GetProperty("points").EnumerateArray())db.Forecasts.Add(new DemandForecast{RunId=run.Id,VariantId=variant,WeekStart=DateTime.Parse(point.GetProperty("week_start").GetString()!),PredictedUnits=point.GetProperty("units").GetDouble()});
 var inventory=await db.Inventory.FindAsync(variant);if(inventory!=null){var total=f.GetProperty("points").EnumerateArray().Sum(p=>p.GetProperty("units").GetDouble());int available=inventory.OnHand-inventory.Reserved;int safety=(int)Math.Ceiling(total*.25);int need=Math.Max(0,(int)Math.Ceiling(total)+safety-available);db.Replenishments.Add(new ReplenishmentSuggestion{RunId=run.Id,VariantId=variant,Available=available,SafetyStock=safety,SuggestedQty=need,Explanation=$"4-week demand {total:F1}, safety {safety}, available {available}, incoming 0 (not tracked in MVP)."});}
 }
 await db.SaveChangesAsync();return Results.Ok(new{run.Id,run.ModelVersion,run.BaselineMae,run.ModelMae,run.BaselineWape,run.ModelWape,run.Notes});
}).RequireAuthorization("AdminOnly");
// Post-deployment monitoring compares stored forecasts to subsequently observed full weeks.
// Missing observations and stockout-tainted weeks are excluded rather than treated as zero demand.
app.MapGet("/api/admin/forecast/monitor",async(StoreDb db,IHttpClientFactory clients)=>{
 var utcNow=DateTime.UtcNow;
 var runs=await db.ForecastRuns.AsNoTracking().OrderByDescending(r=>r.Id).Take(5).ToListAsync();
 if(runs.Count==0)return Results.Ok(new{series=Array.Empty<object>(),message="No saved forecast runs"});
 var runIds=runs.Select(r=>r.Id).ToList();
 var forecasts=await db.Forecasts.AsNoTracking().Where(f=>runIds.Contains(f.RunId)&&f.WeekStart.AddDays(7)<=utcNow).ToListAsync();
 if(forecasts.Count==0)return Results.Ok(new{series=Array.Empty<object>(),message="No completed forecast weeks yet"});
 var start=forecasts.Min(f=>f.WeekStart);
 var end=forecasts.Max(f=>f.WeekStart).AddDays(7);
 var sales=await db.DailySales.AsNoTracking().Where(s=>s.DateUtc>=start&&s.DateUtc<end).ToListAsync();
 var byWeek=sales.GroupBy(x=>new{x.VariantId,Week=x.DateUtc.Date.AddDays(-((int)x.DateUtc.DayOfWeek+6)%7)})
   .ToDictionary(g=>(g.Key.VariantId,g.Key.Week),g=>new{Units=g.Sum(x=>x.Units),Stockout=g.Any(x=>x.Stockout)});
 var observations=new List<object>();
 foreach(var f in forecasts){
  if(!byWeek.TryGetValue((f.VariantId,f.WeekStart.Date),out var actual)||actual.Stockout)continue;
  var run=runs.FirstOrDefault(r=>r.Id==f.RunId);
  if(run==null||run.CreatedAt>=f.WeekStart)continue; // verify prediction was made before target week
  observations.Add(new{variant_id=f.VariantId,week_start=f.WeekStart.ToString("yyyy-MM-dd"),
    predicted_units=f.PredictedUnits,actual_units=actual.Units,model_version=run.ModelVersion+"-run-"+run.Id});
 }
 if(observations.Count==0)return Results.Ok(new{series=Array.Empty<object>(),message="No eligible matched forecast/actual weeks; missing sales are not interpreted as zero"});
 try{
  using var response=await clients.CreateClient("ai").PostAsJsonAsync("/internal/forecast/monitor",new{observations});
  var payload=await response.Content.ReadAsStringAsync();
  return response.IsSuccessStatusCode?Results.Content(payload,"application/json"):Results.Problem(payload,statusCode:(int)response.StatusCode);
 }catch(HttpRequestException){return Results.Problem("AI monitoring service offline",statusCode:503);}
 catch(TaskCanceledException){return Results.Problem("AI monitoring timed out",statusCode:504);}
}).RequireAuthorization("AdminOnly");
// Admin-only what-if simulation. No inventory mutation and no PO creation.
app.MapPost("/api/admin/simulation/run",async(JsonElement scenario,IHttpClientFactory clients)=>{
 var client=clients.CreateClient("ai");
 try{
  using var response=await client.PostAsJsonAsync("/internal/simulation/run",scenario);
  var responseBody=await response.Content.ReadAsStringAsync();
  if(!response.IsSuccessStatusCode)return Results.Problem(responseBody,statusCode:(int)response.StatusCode);
  return Results.Content(responseBody,"application/json");
 }catch(HttpRequestException){return Results.Problem("AI service is offline",statusCode:503);}
 catch(TaskCanceledException){return Results.Problem("AI service timed out",statusCode:504);}
}).RequireAuthorization("AdminOnly").RequireRateLimiting("auth");
// Read-only replenishment preview. Uses latest stored forecast and inventory from SQL Server.
// No approval, stock movement, or purchase order is created by this endpoint.
app.MapPost("/api/admin/replenishment/preview/{variantId:int}",async(int variantId,ReplenishmentPreviewReq req,StoreDb db,IHttpClientFactory clients)=>{
 if(req.LeadTimeDays<1||req.SafetyDays<0||req.IncomingBeforeLead<0||req.PackSize<1||req.MinOrderQty<0||req.Budget<0)
  return Results.BadRequest(new{error="Invalid replenishment parameters"});
 var variant=await db.Variants.AsNoTracking().Include(v=>v.Inventory).FirstOrDefaultAsync(v=>v.Id==variantId&&v.Active);
 if(variant==null||variant.Inventory==null)return Results.NotFound(new{error="SKU or inventory not found"});
 var latestRun=await db.ForecastRuns.AsNoTracking().OrderByDescending(r=>r.Id).Select(r=>r.Id).FirstOrDefaultAsync();
 if(latestRun==0)return Results.Conflict(new{error="No forecast run available. Train/evaluate forecasts first."});
 var points=await db.Forecasts.AsNoTracking().Where(f=>f.RunId==latestRun&&f.VariantId==variantId).OrderBy(f=>f.WeekStart).Select(f=>f.PredictedUnits).ToListAsync();
 if(points.Count==0)return Results.Conflict(new{error="No evaluated forecast for this SKU in latest run"});
 var body=new{
  variant_id=variantId,weekly_forecast=points,
  available=variant.Inventory.OnHand-variant.Inventory.Reserved,
  incoming_before_lead=req.IncomingBeforeLead,lead_time_days=req.LeadTimeDays,
  safety_days=req.SafetyDays,pack_size=req.PackSize,min_order_qty=req.MinOrderQty,
  unit_cost=(double)variant.Cost,budget=(double?)req.Budget
 };
 try{
  using var response=await clients.CreateClient("ai").PostAsJsonAsync("/internal/replenishment/preview",body);
  var result=await response.Content.ReadAsStringAsync();
  if(!response.IsSuccessStatusCode)return Results.Problem("AI preview rejected input: "+result,statusCode:(int)response.StatusCode);
  return Results.Content(result,"application/json");
 }catch(HttpRequestException){return Results.Problem("AI service is offline",statusCode:503);}
 catch(TaskCanceledException){return Results.Problem("AI preview timed out",statusCode:504);}
}).RequireAuthorization("AdminOnly");
app.MapGet("/api/admin/forecast/latest",async(StoreDb db)=>{var r=await db.ForecastRuns.AsNoTracking().OrderByDescending(x=>x.Id).FirstOrDefaultAsync();if(r==null)return Results.Ok(new{run=(object?)null,points=Array.Empty<object>(),suggestions=Array.Empty<object>()});var pts=await db.Forecasts.Where(f=>f.RunId==r.Id).ToListAsync();var sug=await db.Replenishments.Where(s=>s.RunId==r.Id).ToListAsync();return Results.Ok(new{run=r,points=pts,suggestions=sug});}).RequireAuthorization("AdminOnly");
app.MapPost("/api/admin/replenishment/{id:long}/approve",async(long id,ClaimsPrincipal user,StoreDb db)=>{var s=await db.Replenishments.FindAsync(id);if(s==null)return Results.NotFound();if(s.Status!="Proposed")return Results.Conflict(new{error="Already processed"});s.Status="Approved";db.AuditLogs.Add(new AuditLog{ActorId=U(user),Action="ApproveReplenishment",Reference=id.ToString()});await db.SaveChangesAsync();return Results.Ok(s);}).RequireAuthorization("AdminOnly");
app.MapPost("/api/ai/chat",async(ChatReq req,StoreDb db,IConfiguration settings,IHttpClientFactory http)=>{
 // Deterministic grounded advice by default; no pretence of a connected LLM.
 if(string.IsNullOrWhiteSpace(req.Message)||req.Message.Length>1000)return Results.BadRequest();var all=await db.Products.AsNoTracking().Include(p=>p.Variants).ThenInclude(v=>v.Inventory).Where(p=>p.Active).ToListAsync();var words=req.Message.ToLowerInvariant().Split(' ',StringSplitOptions.RemoveEmptyEntries);var matched=all.Select(p=>new{p,score=words.Count(w=>w.Length>2&&(p.Name+" "+p.Brand+" "+p.Description).ToLowerInvariant().Contains(w))}).Where(x=>x.score>0).OrderByDescending(x=>x.score).Take(3).Select(x=>x.p).ToList();// Optional LLM mode. Only a small grounded product subset is sent; never expose internal user records.
 if(settings.GetValue<bool>("LLM:Enabled")&&!string.IsNullOrWhiteSpace(settings["LLM:ApiKey"])){
  var grounded=matched.Count>0?matched:all.Take(6).ToList();
  var facts=grounded.Select(p=>new {p.Name,p.Brand,p.Description,variants=p.Variants.Where(v=>v.Active).Select(v=>new{v.SKU,v.Label,v.Price,Available=v.Inventory==null?0:v.Inventory.OnHand-v.Inventory.Reserved})});
  var system="Bạn là tư vấn viên của SMART TECH STORE. Chỉ sử dụng JSON dữ liệu sản phẩm cung cấp trong tin nhắn hệ thống. Không bịa thông số, giá, khuyến mãi, chính sách, tồn kho. Nếu dữ liệu không đủ thì nói chưa xác định. Không yêu cầu mật khẩu/thẻ ngân hàng, không tự đặt hàng. Trả lời súc tích bằng tiếng Việt. Sản phẩm: "+JsonSerializer.Serialize(facts);
  try{
    using var request=new HttpRequestMessage(HttpMethod.Post,"v1/chat/completions");
    request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",settings["LLM:ApiKey"]);
    request.Content=JsonContent.Create(new{model=settings["LLM:Model"]??"gpt-4.1-mini",temperature=0.2,max_tokens=400,messages=new[]{new{role="system",content=system},new{role="user",content=req.Message}}});
    using var resp=await http.CreateClient("llm").SendAsync(request);
    if(resp.IsSuccessStatusCode){using var parsed=JsonDocument.Parse(await resp.Content.ReadAsStringAsync());var answer=parsed.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();if(!string.IsNullOrWhiteSpace(answer))return Results.Ok(new{mode="llm-grounded",reply=answer,products=grounded.Select(P)});}
  }catch(Exception){ /* Explicit fallback to deterministic catalog search. Do not expose provider credentials. */ }
 }
 if(matched.Count==0)return Results.Ok(new{mode="catalog-rule-based",reply="Mình chưa tìm được sản phẩm phù hợp trong danh mục. Bạn cho biết loại thiết bị, ngân sách và nhu cầu nhé.",products=Array.Empty<object>()});return Results.Ok(new{mode="catalog-rule-based",reply="Mình tìm được sản phẩm liên quan trong danh mục. Giá và số lượng hiển thị được lấy từ cơ sở dữ liệu; bạn có thể mở chi tiết để kiểm tra cấu hình.",products=matched.Select(P)});
});
// Development-only first-run database creation. Never use EnsureCreated in production or
// with an EF migrations-managed database. Enabled explicitly by the local launcher.
if(app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Demo:AutoCreate")){
 using var initScope=app.Services.CreateScope();
 var initDb=initScope.ServiceProvider.GetRequiredService<StoreDb>();
 await initDb.Database.EnsureCreatedAsync();
}
// DEMO seeding is explicit and disabled by default.
if(app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Demo:Seed"))
{
 using var scope=app.Services.CreateScope();
 var db=scope.ServiceProvider.GetRequiredService<StoreDb>();
 await db.Database.EnsureCreatedAsync();
 var added=await RealCatalogSeed.SeedAsync(db);
 Console.WriteLine($"STS real-model catalog: {added} new products added. Price/stock NOT set; merchant validation required.");
}
// One-time administrator creation via CLI: dotnet run -- --create-admin email password name
if(args.Length>=3&&args[0]=="--create-admin"){
 using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<StoreDb>();await db.Database.EnsureCreatedAsync();var email=args[1].ToLowerInvariant();if(args[2].Length<12)throw new Exception("Admin password must be >= 12 chars");if(await db.Users.AnyAsync(x=>x.Email==email))throw new Exception("Email already exists");db.Users.Add(new AppUser{Email=email,PasswordHash=BCrypt.Net.BCrypt.HashPassword(args[2]),Name=args.Length>3?args[3]:"Administrator",Role="Admin"});await db.SaveChangesAsync();Console.WriteLine("Admin created. Stop command and start server normally.");return;
}
BusinessAnalytics.Map(app);
DecisionSupport.Map(app);
app.Run();
record RegisterReq(string Name,string Email,string Password);record LoginReq(string Email,string Password);record CartReq(int VariantId,int Quantity);record QtyReq(int Quantity);record OrderReq(string Recipient,string Phone,string Address,string PaymentMethod);record StatusReq(string Status);record ReceiveReq(int Quantity,string Reference);record ChatReq(string Message);

record CategoryReq(string Name,string Slug);record ProductCreateReq(int CategoryId,string Name,string Slug,string Brand,string Description,string? ImageUrl,string SKU,string VariantLabel,decimal Price,decimal Cost,int InitialStock);record ProductUpdateReq(string Name,string Description,string? ImageUrl,bool Active);record VariantCreateReq(string SKU,string Label,decimal Price,decimal Cost);record VariantPricingReq(decimal Price,decimal Cost);

record PreferenceReq(bool MarketingOptIn);

record ReplenishmentPreviewReq(int LeadTimeDays,int SafetyDays,int IncomingBeforeLead,int PackSize,int MinOrderQty,decimal? Budget);
