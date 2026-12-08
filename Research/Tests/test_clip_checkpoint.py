"""Checkpoint selection regressions; no weights downloaded or inference claimed."""
import sys
import unittest
from pathlib import Path
from unittest.mock import Mock

sys.path.insert(0,str(Path(__file__).parents[1]))
from assistant.vision import load_checkpoint, MODEL, REVISION


class ClipCheckpointTests(unittest.TestCase):
    def test_official_pinned_bin_selected_on_supported_torch(self):
        model_type=Mock()
        result=load_checkpoint(model_type,'2.6.0+cpu')
        model_type.from_pretrained.assert_called_once_with(MODEL,revision=REVISION,use_safetensors=False)
        self.assertIs(result,model_type.from_pretrained.return_value)

    def test_old_torch_rejected_before_loading(self):
        model_type=Mock()
        with self.assertRaisesRegex(RuntimeError,'PyTorch >= 2.6.0'):
            load_checkpoint(model_type,'2.5.1+cu121')
        model_type.from_pretrained.assert_not_called()

    def test_model_download_error_is_not_silently_replaced(self):
        model_type=Mock()
        model_type.from_pretrained.side_effect=OSError('download failed')
        with self.assertRaisesRegex(OSError,'download failed'):
            load_checkpoint(model_type,'2.14.1+cpu')


if __name__=='__main__':unittest.main()
