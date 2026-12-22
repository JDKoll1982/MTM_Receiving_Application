import os, sys, tempfile, subprocess, pathlib, unittest
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/"scripts"))
from inventory_history import inventory

class InventoryTests(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory()
        self.repo=pathlib.Path(self.tmp.name)
        self.counter=0
        self.git("init","-b","main")
        self.git("config","user.email","test@example.invalid")
        self.git("config","user.name","Test")
    def tearDown(self): self.tmp.cleanup()
    def git(self,*args):
        self.counter+=1
        env=dict(os.environ,GIT_AUTHOR_DATE=f"2026-01-01T00:{self.counter:02}:00Z",GIT_COMMITTER_DATE=f"2026-01-01T00:{self.counter:02}:00Z")
        return subprocess.check_output(["git","-C",str(self.repo),*args],stderr=subprocess.PIPE,env=env,text=True).strip()
    def commit(self,name,body):
        (self.repo/name).write_text(body)
        self.git("add",name); self.git("commit","-m",body)
        return self.git("rev-parse","HEAD")
    def test_merge_revert_and_body_match(self):
        self.commit("first","Initial")
        base=self.commit("release","Release application\n\nVersion 6.0.0")
        self.git("checkout","-b","side")
        side=self.commit("side","Secondary feature")
        self.git("checkout","main")
        first=self.commit("main","New behavior")
        self.git("merge","--no-ff","side","-m","Merge side")
        later=self.commit("release","Revert application version to 6.0.0")
        r=inventory(self.repo,"main")
        self.assertEqual(r["baseline"],base)
        self.assertEqual(r["head"],later)
        self.assertEqual(r["count"],4)
        self.assertEqual({side,first,later}.issubset({x["sha"] for x in r["commits"]}),True)
        self.assertNotIn(base,[x["sha"] for x in r["commits"]])
        self.assertEqual(len(r["reachable_matches"]),2)
        self.assertTrue(all(x["disposition"]=="needs-review" for x in r["commits"]))
    def test_no_release(self):
        self.commit("initial","Initial")
        with self.assertRaises(ValueError): inventory(self.repo,"main")
    def test_off_branch_earlier_match_requires_approval(self):
        self.commit("initial","Initial")
        self.git("checkout","-b","side")
        self.commit("off","6.0.0 off branch")
        self.git("checkout","main")
        base=self.commit("release","Release 6.0.0")
        self.commit("later","Update")
        with self.assertRaises(ValueError): inventory(self.repo,"main")
        self.assertEqual(inventory(self.repo,"main",baseline=base)["baseline"],base)
if __name__=="__main__": unittest.main()
