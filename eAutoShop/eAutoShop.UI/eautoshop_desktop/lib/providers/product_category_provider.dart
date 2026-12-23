import 'package:eautoshop_desktop/models/catalog/catalog_name_request.dart';
import 'package:eautoshop_desktop/models/product_category/product_category.dart';
import 'package:eautoshop_desktop/models/search_result.dart';
import 'package:eautoshop_desktop/providers/base_provider.dart';

class ProductCategoryProvider
    extends BaseProvider<ProductCategory, CatalogNameRequest> {
  ProductCategoryProvider() : super('ProductCategory');

  List<ProductCategory> categories = [];
  int countOfItems = 0;
  bool isLoading = false;

  Future<void> getCategories({
    String? name,
    int? page,
    int pageSize = 100,
  }) async {
    isLoading = true;
    notifyListeners();

    try {
      final SearchResult<ProductCategory> searchResult = page == null
          ? await getAllPages(
              filter: {'name': name},
              fromJson: ProductCategory.fromJson,
            )
          : await get(
              filter: {'name': name, 'page': page, 'pageSize': pageSize},
              fromJson: ProductCategory.fromJson,
            );

      categories = searchResult.result;
      countOfItems = searchResult.count;
    } catch (_) {
      categories = [];
      countOfItems = 0;
      rethrow;
    } finally {
      isLoading = false;
      notifyListeners();
    }
  }

  Future<void> insertCategory(CatalogNameRequest request) async {
    await insert(request, toJson: (item) => item.toJson());
  }

  Future<void> updateCategory(int id, CatalogNameRequest request) async {
    await update(id: id, item: request, toJson: (item) => item.toJson());
  }

  Future<void> deleteCategory(int id) async {
    await delete(id);
  }
}
