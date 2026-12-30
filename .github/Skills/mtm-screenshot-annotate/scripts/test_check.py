from check import check,Path,json,struct
import tempfile,unittest
class Tests(unittest.TestCase):
    def setUp(self):
        d=tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.f=Path(d.name)/'Demo'
        (self.f/'raw').mkdir(parents=True)
        (self.f/'raw/a.png').write_bytes(bytes.fromhex('89504e470d0a1a0a')+bytes(8)+struct.pack('>II',500,500))
        (self.f/'Demo.json').write_text('{"workflowName":"Demo","steps":[{"fileName":"a.png"}]}')
    def run_case(self,**props):
        p=self.f/'case.json'
        p.write_text(json.dumps(dict(workflow='Demo',schemaVersion=1,images=[dict(source='a.png',**props)])))
        check(self.f,p)
    def test_safe(self): self.run_case(crop=[10,10,490,490])
    def test_crop(self):
        with self.assertRaises(ValueError): self.run_case(crop=[20,0,490,70])
    def test_zoom(self):
        with self.assertRaisesRegex(ValueError,'zoom conflicts'): self.run_case(redactions=[dict(box=[30,30,10,10],mode='solid')],zooms=[dict(source=[28,28,5,5],target=[100,100,20,20])])
    def test_badge(self):
        with self.assertRaisesRegex(ValueError,'collision'): self.run_case(callouts=[dict(number=1,box=[30,30,20,20],badge=[15,15])])
if __name__=='__main__':unittest.main()
