import re, sys, tempfile, unittest
from pathlib import Path
from xml.etree import ElementTree
skill=Path(__file__).resolve().parents[1]
root=skill.parents[2]
sys.dont_write_bytecode=True
sys.path.insert(0,str(skill/'scripts'))
from inventory import scan

class Kit(unittest.TestCase):
    def test_inventory(self):
        with tempfile.TemporaryDirectory() as tmp:
            p=Path(tmp)
            (p/'Sample.cs').write_text('Debug.WriteLine("secret-marker");\ncatch (Exception ex) { logger.LogError(ex.ToString()); }')
            (p/'bin').mkdir()
            (p/'bin/Test.cs').write_text('Debug.WriteLine("skip");')
            hits=scan(p)
            self.assertEqual(len(hits['matches']),1)
            self.assertNotIn('secret-marker',str(hits))
            lines=hits['matches'][0]['lines']
            for key in ['debug','exceptions','logging','sensitive-review']:self.assertIn(key,lines)
    def test_sql_contract(self):
        sql=(root/'database/001-bootstrap.sql').read_text(encoding='utf8')
        self.assertEqual(sql.count('CREATE PROCEDURE'),3)
        self.assertNotRegex(sql,r'(?i)\b(DROP|TRUNCATE|ALTER)\b')
        self.assertEqual(re.findall(r'USE (\w+);',sql),['mtm_feedback'])
        for app in ['WAITLIST','RECEIVING','WIP']:self.assertIn("('"+app+"',",sql)
        self.assertIn('UNIQUE KEY uq_request(app,request_id)',sql)
        self.assertIn('AND revision=p_Revision',sql)
        board=sql.split('VIEW winui3_board AS')[1].split(';')[0]
        for value in ['actor','safe_context','t.detail','t.title']: self.assertNotIn(value,board)
        self.assertIn('approved_utc IS NOT NULL',board)
        params=re.findall(r'IN p_(\w+) ',sql.split('winui3_ticket_Submit(')[1].split('OUT p_Id')[0])
        cs=(skill/'templates/Feedback.cs.txt').read_text(encoding='utf8')
        self.assertEqual(set(params),set(re.findall(r'\["(\w+)"\]',cs)))
    def test_links(self):
        for f in root.rglob('*.md'):
            for ref in re.findall(r'\]\(([^)]+)\)',f.read_text(encoding='utf8')):
                if '://' not in ref:self.assertTrue((f.parent/ref).exists(),ref)
    def test_markup(self):
        for xaml in (skill/'templates').glob('*.xaml.txt'):ElementTree.parse(xaml)
    def test_typed_trail(self):
        cs=(skill/'templates/Diagnostics.cs.txt').read_text(encoding='utf8')
        self.assertIn('events.Count >= 30',cs)
        self.assertNotIn('string ',cs)
        self.assertIn('if (current is not null) return current;',cs)
if __name__=='__main__':unittest.main()
