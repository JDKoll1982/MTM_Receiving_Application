from pathlib import Path
root=Path(__file__).resolve().parents[4]
source=(root/'database/001-bootstrap.sql').read_text(encoding='utf8')
if source.count('mtm_feedback') != 2 or 'CREATE DATABASE mtm_feedback ' not in source or 'USE mtm_feedback;' not in source:
    raise SystemExit('Unexpected schema declarations. Review before rendering.')
out=root/'database/001-sandbox.generated.sql'
with out.open('x',encoding='utf8') as f:
    f.write(source.replace('mtm_feedback','mtm_feedback_test'))
print(out)
