import { ManagementLayout } from "./ManagementLayout";
import type { ManagementMenuItem } from "../shared/components/management/ManagementSidebar";
import { useNavigate, useSearchParams } from "react-router";
import { useMyShops } from "../features/seller/shops/hooks/useMyShops";
import { SellerShopContext } from "../features/seller/context/SellerShopContext";

const sellerMenuItems: ManagementMenuItem[] = [
	{
		label: "Tổng quan",
		path: "/seller",
		icon: "bi-speedometer2",
		end: true,
	},
	{
		label: "Quản lý cửa hàng",
		path: "/seller/shops",
		icon: "bi-shop",
	},
	{
		label: "Quản lý sản phẩm",
		path: "/seller/products",
		icon: "bi-box-seam",
	},
	{
		label: "Quản lý đơn hàng",
		path: "/seller/orders",
		icon: "bi-cart-check",
	},
	{
		label: "Quản lý gói AI",
		path: "/seller/subscriptions",
		icon: "bi-stars",
	},
	{
		label: "Thanh toán",
		path: "/seller/payments",
		icon: "bi-wallet2",
	},
	{
		label: "Đánh giá sản phẩm",
		path: "/seller/reviews",
		icon: "bi-star",
	},
];

export const SellerLayout = () => {
	const navigate = useNavigate();
	const [searchParams] = useSearchParams();

	const { data: shops = [], isLoading, isError } = useMyShops();

	const requestedShopId = searchParams.get("shopId");

	const selectedShop =
		shops.find((shop) => String(shop.id) === requestedShopId) ??
		shops.find((shop) => shop.status === "Active") ??
		shops[0];

	const shopId = selectedShop?.id != null ? String(selectedShop.id) : null;

	const shopQuery = shopId ? `?shopId=${encodeURIComponent(shopId)}` : "";

	return (
		<SellerShopContext.Provider
			value={{
				shopId,
				selectedShop,
				shops,
				isLoading,
			}}
		>
			<ManagementLayout
				title="Kênh người bán"
				homePath={`/seller${shopQuery}`}
				menuItems={sellerMenuItems.map((item) => ({
					...item,
					path: `${item.path}${shopQuery}`,
				}))}
				toolbar={
					<div className="bg-body border-bottom px-3 py-3">
						<div className="d-flex align-items-center gap-3">
							<label htmlFor="seller-shop" className="fw-semibold">
								Cửa hàng:
							</label>

							<select
								id="seller-shop"
								className="form-select"
								style={{ maxWidth: 320 }}
								value={shopId ?? ""}
								disabled={isLoading || shops.length === 0}
								onChange={(event) =>
									navigate(
										`/seller?shopId=${encodeURIComponent(event.target.value)}`,
									)
								}
							>
								{shops.length === 0 && (
									<option value="">
										{isLoading ? "Đang tải..." : "Chưa có cửa hàng"}
									</option>
								)}

								{shops.map((shop) => (
									<option key={shop.id} value={String(shop.id)}>
										{shop.name} - {shop.status}
									</option>
								))}
							</select>

							{isError && (
								<span className="text-danger">Không tải được cửa hàng.</span>
							)}
						</div>
					</div>
				}
			/>
		</SellerShopContext.Provider>
	);
};
