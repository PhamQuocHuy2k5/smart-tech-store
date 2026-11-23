using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Mail;
namespace SmartTech.Api;
/// <summary>Small-project outbox processor. Production deployments should use a durable job queue
/// and row claiming/leases to support multiple simultaneous worker instances.</summary>
public sealed class EngagementWorker(IServiceScopeFactory scopeFactory,IConfiguration settings,ILogger<EngagementWorker> logger):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken stop){
  while(!stop.IsCancellationRequested){try{await Cycle(stop);}catch(Exception ex){logger.LogError(ex,"Outbox worker failed");}
   try{await Task.Delay(TimeSpan.FromSeconds(Math.Max(20,settings.GetValue("Notifications:ScanSeconds",90))),stop);}catch(OperationCanceledException){break;}}
 }
 private async Task Cycle(CancellationToken ct){
  using var scope=scopeFactory.CreateScope();var db=scope.ServiceProvider.GetRequiredService<StoreDb>();var now=DateTime.UtcNow;
  if(settings.GetValue<bool>("Notifications:CartReminderEnabled")){
   var inactive=await db.CartItems.Where(c=>c.UpdatedAt<=now.AddHours(-1)).Select(c=>c.UserId).Distinct().Take(100).ToListAsync(ct);
   foreach(var userId in inactive){var u=await db.Users.FindAsync(new object[]{userId},ct);if(u?.MarketingOptIn!=true)continue;
    var dedup=$"cart-reminder:{userId}:{now:yyyyMMdd}";
    if(await db.Notifications.AnyAsync(n=>n.DedupKey==dedup,ct))continue;
    db.Notifications.Add(new Notification{UserId=userId,Kind="CartReminder",Title="Bạn cần hỗ trợ hoàn tất mua sắm?",Body="Giỏ hàng của bạn vẫn còn sản phẩm. Bạn có thể mở giỏ để xem lại hoặc hỏi trợ lý về sản phẩm.",DedupKey=dedup});
   }
   await db.SaveChangesAsync(ct);
  }
  if(!settings.GetValue<bool>("Email:Enabled"))return;
  var host=settings["Email:Host"];var from=settings["Email:FromAddress"];
  if(string.IsNullOrWhiteSpace(host)||string.IsNullOrWhiteSpace(from))return;
  var jobs=await db.MailOutbox.Where(m=>m.Status=="Pending"&&m.Attempts<5&&(m.NextAttemptAt==null||m.NextAttemptAt<=now)).OrderBy(m=>m.Id).Take(10).ToListAsync(ct);
  foreach(var m in jobs){try{
   using var smtp=new SmtpClient(host,settings.GetValue("Email:Port",587)){EnableSsl=settings.GetValue("Email:UseSsl",true),DeliveryMethod=SmtpDeliveryMethod.Network};
   var username=settings["Email:Username"];var password=settings["Email:Password"];
   if(!string.IsNullOrWhiteSpace(username))smtp.Credentials=new NetworkCredential(username,password);
   using var mail=new MailMessage(new MailAddress(from,settings["Email:FromName"]??"SMART TECH STORE"),new MailAddress(m.Recipient)){Subject=m.Subject,Body=m.Body,IsBodyHtml=false};
   await smtp.SendMailAsync(mail,ct);m.Status="Sent";m.SentAt=DateTime.UtcNow;m.LastError="";
  }catch(Exception ex){m.Attempts++;m.LastError=ex.GetType().Name+": "+ex.Message[..Math.Min(200,ex.Message.Length)];m.NextAttemptAt=DateTime.UtcNow.AddMinutes(Math.Min(60,5*m.Attempts));if(m.Attempts>=5)m.Status="Failed";logger.LogWarning("Failed sending email job {Id}: {Error}",m.Id,m.LastError);}
   await db.SaveChangesAsync(ct);
  }
 }
}
