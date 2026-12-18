import json
import shutil
import tempfile
import unittest
from pathlib import Path
import sys

SCRIPT_DIR=Path(__file__).resolve().parents[1]/"scripts"
sys.path.insert(0,str(SCRIPT_DIR))
from validate_guide import validate_guide

EXAMPLE=Path(__file__).resolve().parents[1]/"examples"/"receiving-transaction"

class ValidateGuideTests(unittest.TestCase):
    def test_review_example_is_valid(self):
        errors,guide,_=validate_guide(EXAMPLE)
        self.assertEqual([],errors)
        self.assertEqual("review",guide["status"])

    def test_final_guide_requires_logo_and_screenshots(self):
        with tempfile.TemporaryDirectory() as td:
            target=Path(td)/"guide"
            shutil.copytree(EXAMPLE,target)
            data=json.loads((target/"guide.json").read_text())
            data["status"]="final"
            data["require_screenshots"]=True
            (target/"guide.json").write_text(json.dumps(data))
            errors,_,_=validate_guide(target)
            joined="\n".join(errors)
            self.assertIn("official MTM logo",joined)
            self.assertIn("requires a real screenshot",joined)

    def test_unsafe_screenshot_path_is_rejected(self):
        with tempfile.TemporaryDirectory() as td:
            target=Path(td)/"guide"
            shutil.copytree(EXAMPLE,target)
            path=target/"sections"/"02-procedure.json"
            data=json.loads(path.read_text())
            data["steps"][0]["screenshot_path"]="../../outside.png"
            path.write_text(json.dumps(data))
            with self.assertRaises(ValueError):
                validate_guide(target)

if __name__=="__main__":
    unittest.main()
