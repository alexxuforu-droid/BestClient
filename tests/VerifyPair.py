import os
from pathlib import Path
import qrcode

root = Path(os.environ["RUNNER_TEMP"])
qr = qrcode.QRCode(version=4, error_correction=qrcode.constants.ERROR_CORRECT_L, mask_pattern=0)
qr.add_data((root / "matrix.txt").read_text(), optimize=0)
qr.make(fit=False)
assert bytes(int(v) for row in qr.get_matrix() for v in row) == (root / "matrix.bin").read_bytes()
print("PASS phone pairing QR matches independent encoder")
