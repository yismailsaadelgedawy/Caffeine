## General Instructions:
- Prior to committing, run all relevant tests
- Do not commit automatically
- No em dashes (—) in the UI
- Any tool that you want to use, that is not available, ask for permission to install it
- After each completed stage, document in `PLAN.md`
- If a concurrency test suite fails, your first assumption must be that the test is NOT flawed and that it has caught
  a race condition, and investigate the race. As a fallback, if there genuinely is not a race condition, then you
  assume the test MAY be flawed.

## Project Specific Instructions:
- Tests to run locally not via GH Actions