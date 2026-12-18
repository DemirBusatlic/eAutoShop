import 'dart:convert';
import 'package:eautoshop_mobile/models/app_notification.dart';
import 'package:eautoshop_mobile/providers/base_provider.dart';
import 'package:eautoshop_mobile/utilities/custom_exception.dart';
import 'package:http/http.dart' as http;

class NotificationProvider extends BaseProvider<AppNotification, Object> {
  NotificationProvider() : super('Notification');

  static const int _pageSize = 20;

  List<AppNotification> notifications = [];

  bool isLoading = false;
  bool isLoadingMore = false;

  int _currentPage = 0;
  int _totalCount = 0;
  int _unreadCount = 0;
  int _requestVersion = 0;
  int _sessionVersion = 0;
  int _countVersion = 0;

  final Set<int> _markingAsRead = {};
  final Set<int> _readIds = {};

  int get unreadCount => _unreadCount;

  bool get hasMore => notifications.length < _totalCount;

  Future<void> fetchNotifications() async {
    final version = ++_requestVersion;

    isLoading = true;
    isLoadingMore = false;
    notifyListeners();

    try {
      final data = await _getPage(1);

      if (version != _requestVersion) {
        return;
      }

      notifications = _parseNotifications(data);

      _totalCount = (data['count'] as num).toInt();
      _currentPage = 1;

      await fetchUnreadCount();
    } on CustomException {
      rethrow;
    } catch (_) {
      throw CustomException('Nije moguće učitati notifikacije.');
    } finally {
      if (version == _requestVersion) {
        isLoading = false;
        notifyListeners();
      }
    }
  }

  Future<void> loadMoreNotifications() async {
    if (isLoading || isLoadingMore || !hasMore) {
      return;
    }

    final version = _requestVersion;
    final nextPage = _currentPage + 1;

    isLoadingMore = true;
    notifyListeners();

    try {
      final data = await _getPage(nextPage);

      if (version != _requestVersion) {
        return;
      }

      final newNotifications = _parseNotifications(data);

      _totalCount = (data['count'] as num).toInt();

      final existingIds = notifications
          .map((notification) => notification.id)
          .toSet();

      notifications.addAll(
        newNotifications.where(
          (notification) => existingIds.add(notification.id),
        ),
      );

      _currentPage = nextPage;

      if (newNotifications.isEmpty) {
        _totalCount = notifications.length;
      }
    } on CustomException {
      rethrow;
    } catch (_) {
      throw CustomException('Nije moguće učitati dodatne notifikacije.');
    } finally {
      if (version == _requestVersion) {
        isLoadingMore = false;
        notifyListeners();
      }
    }
  }

  Future<Map<String, dynamic>> _getPage(int page) async {
    final uri = Uri.parse('${BaseProvider.baseUrl}/$endpoint').replace(
      queryParameters: {
        'page': page.toString(),
        'pageSize': _pageSize.toString(),
      },
    );

    final response = await http
        .get(uri, headers: await createHeaders())
        .timeout(const Duration(seconds: 15));

    if (response.statusCode < 200 || response.statusCode >= 300) {
      handleHttpError(response);
    }

    return jsonDecode(response.body) as Map<String, dynamic>;
  }

  List<AppNotification> _parseNotifications(Map<String, dynamic> data) {
    final result = data['result'] as List<dynamic>;

    return result.map((item) {
      final json = item as Map<String, dynamic>;

      if (_readIds.contains(json['id'])) {
        json['isRead'] = true;
      }

      return AppNotification.fromJson(json);
    }).toList();
  }

  Future<void> fetchUnreadCount() async {
    final version = ++_countVersion;

    try {
      final response = await http
          .get(
            Uri.parse('${BaseProvider.baseUrl}/$endpoint/UnreadCount'),
            headers: await createHeaders(),
          )
          .timeout(const Duration(seconds: 15));

      if (version != _countVersion) {
        return;
      }

      if (response.statusCode < 200 || response.statusCode >= 300) {
        handleHttpError(response);
      }

      _unreadCount = (jsonDecode(response.body) as num).toInt();

      notifyListeners();
    } on CustomException {
      rethrow;
    } catch (_) {
      throw CustomException(
        'Nije moguće učitati broj nepročitanih notifikacija.',
      );
    }
  }

  Future<void> markAsRead(int id) async {
    if (!_markingAsRead.add(id)) {
      return;
    }

    final session = _sessionVersion;

    try {
      final response = await http
          .put(
            Uri.parse('${BaseProvider.baseUrl}/$endpoint/MarkAsRead/$id'),
            headers: await createHeaders(),
          )
          .timeout(const Duration(seconds: 15));

      if (session != _sessionVersion) {
        return;
      }

      if (response.statusCode < 200 || response.statusCode >= 300) {
        handleHttpError(response);
      }

      final updated = AppNotification.fromJson(
        jsonDecode(response.body) as Map<String, dynamic>,
      );

      final index = notifications.indexWhere(
        (notification) => notification.id == updated.id,
      );

      if (updated.isRead) {
        _readIds.add(updated.id);
      }

      if (index != -1) {
        final wasUnread = !notifications[index].isRead;

        notifications[index] = updated;

        if (wasUnread && updated.isRead && _unreadCount > 0) {
          _unreadCount--;
        }

        notifyListeners();
      }

      try {
        await fetchUnreadCount();
      } on CustomException {
        return;
      }
    } on CustomException {
      rethrow;
    } catch (_) {
      throw CustomException('Nije moguće označiti notifikaciju kao pročitanu.');
    } finally {
      if (session == _sessionVersion) {
        _markingAsRead.remove(id);
      }
    }
  }

  void clear() {
    _requestVersion++;
    _sessionVersion++;
    _countVersion++;

    notifications = [];

    _currentPage = 0;
    _totalCount = 0;
    _unreadCount = 0;

    _markingAsRead.clear();
    _readIds.clear();

    isLoading = false;
    isLoadingMore = false;

    notifyListeners();
  }
}
