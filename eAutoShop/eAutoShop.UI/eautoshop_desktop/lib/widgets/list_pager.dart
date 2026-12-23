import 'package:flutter/material.dart';

class ListPager extends StatelessWidget {
  const ListPager({
    super.key,
    required this.page,
    required this.count,
    required this.onPage,
  });

  static const size = 10;
  final int page;
  final int count;
  final ValueChanged<int> onPage;

  @override
  Widget build(BuildContext context) {
    final pages = (count / size).ceil();
    if (pages <= 1 && page == 1) {
      return const SizedBox.shrink();
    }
    return Row(
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        IconButton(
          tooltip: 'Prethodna stranica',
          onPressed: page > 1 ? () => onPage(page - 1) : null,
          icon: const Icon(Icons.chevron_left),
        ),
        Text(
          'Stranica $page od ${pages < page ? page : pages}  ·  Ukupno: $count',
        ),
        IconButton(
          tooltip: 'Sljedeća stranica',
          onPressed: page < pages ? () => onPage(page + 1) : null,
          icon: const Icon(Icons.chevron_right),
        ),
      ],
    );
  }
}
