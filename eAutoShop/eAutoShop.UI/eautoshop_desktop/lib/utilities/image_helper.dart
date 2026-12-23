import 'dart:convert';
import 'dart:typed_data';

class ImageHelper {
  static final _cache = <String, Uint8List>{};
  static int _cacheBytes = 0;
  static const _limit = 8 * 1024 * 1024;

  static Uint8List? decode(String? value) {
    if (value == null || value.isEmpty) {
      return null;
    }
    final cached = _cache.remove(value);
    if (cached != null) {
      _cache[value] = cached;
      return cached;
    }

    try {
      final bytes = base64Decode(value.substring(value.indexOf(',') + 1));
      if (bytes.isEmpty) {
        return null;
      }
      if (bytes.length <= _limit) {
        while (_cache.isNotEmpty &&
            (_cache.length >= 128 || _cacheBytes + bytes.length > _limit)) {
          _cacheBytes -= _cache.remove(_cache.keys.first)!.length;
        }
        _cache[value] = bytes;
        _cacheBytes += bytes.length;
      }
      return bytes;
    } on FormatException {
      return null;
    }
  }

  static String encode(Uint8List bytes) {
    if (bytes.length >= 8 &&
        bytes[0] == 0x89 &&
        bytes[1] == 0x50 &&
        bytes[2] == 0x4E &&
        bytes[3] == 0x47 &&
        bytes[4] == 0x0D &&
        bytes[5] == 0x0A &&
        bytes[6] == 0x1A &&
        bytes[7] == 0x0A) {
      return 'data:image/png;base64,${base64Encode(bytes)}';
    }

    if (bytes.length >= 3 &&
        bytes[0] == 0xFF &&
        bytes[1] == 0xD8 &&
        bytes[2] == 0xFF) {
      return 'data:image/jpeg;base64,${base64Encode(bytes)}';
    }

    throw const FormatException('Dozvoljene su samo PNG i JPEG slike.');
  }

  static String? prepareForUpload(String? image) {
    if (image == null || image.isEmpty) {
      return image;
    }

    final content = image.contains(',') ? image.split(',').last : image;

    return encode(base64Decode(content));
  }
}
