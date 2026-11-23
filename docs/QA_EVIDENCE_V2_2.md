# SMART TECH STORE V2.2 – Test evidence (this session)

| Validation | Status | Result |
|---|---|---|
| Hardware compatibility unit tests | PASS | 8/8 in Node 22 with `--experimental-strip-types` |
| Existing Python AI regression | PASS | 39/39 `python -m pytest -q` |
| Catalog/static contract checks | PASS | 10/10 `python tools/VERIFY_SOURCE.py` |
| TypeScript/TSX parse syntax | PASS | 0 parse errors in new TS/TSX and updated main.tsx |
| React production build | NOT TESTED | `npm install` timed out in this container; no build claim |
| ASP.NET Core compile | BLOCKED | .NET SDK absent here |
| Windows SQL Server integration | BLOCKED | SQL Server unavailable here |
| All 250 verified product photos | FAIL REQUIREMENT | Only 17 reference links; 233 labeled category illustrations |
| LLM+RAG / visual search / automatic PC Builder / risk / copilot | NOT IMPLEMENTED | Existing hubs do not prove capability |
| End-to-end UI and checkout | NOT TESTED | Requires actual running Windows services and SQL-backed data |

The 8 compatibility unit tests cover normal pass, socket mismatch, RAM mismatch, case fit, GPU clearance, PSU sizing, missing socket, and invalid numeric measurements. They are **not** API integration tests or browser automation.
