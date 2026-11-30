"""Synthetic schema/journal fixtures, not participant sessions or image-encoder tests."""
import contextlib,copy,datetime,importlib.util,io,json,pathlib,tempfile,unittest
spec=importlib.util.spec_from_file_location('session_validation',pathlib.Path(__file__).parents[1]/'validate_session.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
class SessionValidatorTests(unittest.TestCase):
 def setUp(self):
  self.temp=tempfile.TemporaryDirectory();self.root=pathlib.Path(self.temp.name);(self.root/'frames').mkdir()
  self.meta={'synthetic_test':True,'session_id':'a'*32,'player_id':'b'*32,'state':'closed','start_utc':'2026-11-30T00:00:00Z','real_world_capture':False,'passthrough_api_used':False,'events_written':2,'frames_written':0,'frames_failed':0,'writes_rejected':0,'writer_error':''}
  self.events=[{'synthetic_test':True,'session_id':'a'*32,'player_id':'b'*32,'event_id':'a'*32+'_e000000001','event_type':'session_start','time_s':0,'utc':'2026-11-30T00:00:00Z','previous_frame_id':''},{'session_id':'a'*32,'player_id':'b'*32,'event_id':'a'*32+'_e000000002','event_type':'session_end','time_s':1,'utc':'2026-11-30T00:00:01Z','previous_frame_id':''}]
 def tearDown(self):self.temp.cleanup()
 def validate(self):
  (self.root/'session_metadata.json').write_text(json.dumps(self.meta));(self.root/'events.jsonl').write_text(''.join(json.dumps(e)+'\n' for e in self.events))
  with contextlib.redirect_stdout(io.StringIO()):return module.validate(self.root)
 def test_clean_event_only_session(self):self.validate()
 def test_incomplete_rejected(self):
  self.meta['state']='recording'
  with self.assertRaises(AssertionError):self.validate()
 def test_bad_clock_rejected(self):
  self.events[1]['utc']='2026-11-30T00:10:00Z'
  with self.assertRaises(AssertionError):self.validate()
 def test_duplicate_id_rejected(self):
  self.events[1]['event_id']=self.events[0]['event_id']
  with self.assertRaises(AssertionError):self.validate()
 def test_unknown_frame_reference_rejected(self):
  self.events[1]['previous_frame_id']='not-written'
  with self.assertRaises(AssertionError):self.validate()
 def test_metadata_counter_mismatch_rejected(self):
  self.meta['events_written']=99
  with self.assertRaises(AssertionError):self.validate()
 def test_loss_rejected(self):
  self.meta['writes_rejected']=1
  with self.assertRaises(AssertionError):self.validate()
 def test_orphan_frame_rejected(self):
  (self.root/'frames'/'unmanifested.jpg').write_bytes(b'synthetic-not-an-image')
  with self.assertRaises(AssertionError):self.validate()
if __name__=='__main__':unittest.main()
