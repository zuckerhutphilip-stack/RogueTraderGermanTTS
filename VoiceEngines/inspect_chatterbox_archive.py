"""Inspect the official NVIDIA archive directory without downloading its payload."""
import io
import urllib.request
import zipfile

URL = "https://developer.download.nvidia.com/assets/ace/speech-model/Chatterbox_Multilingual.zip"


class RemoteArchive(io.RawIOBase):
    def __init__(self, url):
        self.url = url
        with urllib.request.urlopen(urllib.request.Request(url, method="HEAD"), timeout=30) as r:
            self.size = int(r.headers["Content-Length"])
        self.pos = 0

    def readable(self):
        return True

    def seekable(self):
        return True

    def tell(self):
        return self.pos

    def seek(self, offset, whence=0):
        self.pos = (offset if whence == 0 else self.pos + offset if whence == 1
                    else self.size + offset if whence == 2 else -1)
        if self.pos < 0:
            raise ValueError("Invalid seek")
        return self.pos

    def read(self, size=-1):
        size = min(self.size - self.pos, size if size >= 0 else self.size)
        if size <= 0:
            return b""
        if size > 4 * 1024 * 1024:
            raise ValueError("Directory inspection limit exceeded")
        req = urllib.request.Request(self.url, headers={
            "Range": f"bytes={self.pos}-{self.pos + size - 1}"})
        with urllib.request.urlopen(req, timeout=30) as r:
            if r.status != 206:
                raise RuntimeError("Server does not support partial reads")
            data = r.read(size + 1)
        if len(data) != size:
            raise RuntimeError("Incomplete range")
        self.pos += size
        return data


if __name__ == "__main__":
    with RemoteArchive(URL) as remote, zipfile.ZipFile(remote) as archive:
        print("Archive bytes:", remote.size)
        for item in archive.infolist():
            print(item.file_size, item.compress_size, item.filename)
