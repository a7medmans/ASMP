import { inventoryApi, productsApi } from "@/lib/api/inventory";

/** آخر تكلفة معروفة: متوسط التكلفة المرجّح أو سعر التكلفة في المنتج. */
export async function resolvePurchaseUnitCost(productId: number): Promise<{ unitCost: number; taxRate: number }> {
  const product = await productsApi.get(productId);
  let unitCost = product.costPrice > 0 ? product.costPrice : 0;

  try {
    const stock = await inventoryApi.stock({ search: product.sku, pageSize: 10 });
    const row = stock.items.find((s) => s.productId === productId);
    if (row && row.weightedAvgCost > 0) {
      unitCost = row.weightedAvgCost;
    }
  } catch {
    // ignore — fallback to product cost
  }

  if (unitCost <= 0 && product.sellPrice > 0) {
    unitCost = product.sellPrice;
  }

  return { unitCost, taxRate: product.taxRate ?? 15 };
}
