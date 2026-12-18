import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

BASE=Path(__file__).resolve().parents[1]
EXAMPLE=BASE/"examples"/"receiving-transaction"
BUILDER=BASE/"scripts"/"build_guide.py"

class BuildGuideTests(unittest.TestCase):
    def test_builds_individual_sections_and_combined_pdf(self):
        with tempfile.TemporaryDirectory() as td:
            out=Path(td)/"build"
            result=subprocess.run([sys.executable,str(BUILDER),"--source",str(EXAMPLE),"--output-dir",str(out),"--all"],capture_output=True,text=True)
            self.assertEqual(0,result.returncode,result.stdout+result.stderr)
            self.assertTrue((out/"sections"/"01-overview.pdf").is_file())
            self.assertTrue((out/"sections"/"02-procedure.pdf").is_file())
            self.assertTrue((out/"sections"/"03-completion.pdf").is_file())
            self.assertTrue((out/"How-To-REC-XXX.pdf").is_file())

    def test_compiles_a_single_section_on_its_own(self):
        with tempfile.TemporaryDirectory() as td:
            out=Path(td)/"build"
            result=subprocess.run([sys.executable,str(BUILDER),"--source",str(EXAMPLE),"--output-dir",str(out),"--section","overview"],capture_output=True,text=True)
            self.assertEqual(0,result.returncode,result.stdout+result.stderr)
            self.assertTrue((out/"sections"/"01-overview.pdf").is_file())
            self.assertFalse((out/"How-To-REC-XXX.pdf").exists())

if __name__=="__main__":
    unittest.main()
