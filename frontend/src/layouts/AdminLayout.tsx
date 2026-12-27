import { ManagementLayout } from "./ManagementLayout";
import type { ManagementMenuItem } from "../shared/components/management/ManagementSidebar";

const menuItems: ManagementMenuItem[] = [
	{
		label: "Tổng quan",
		path: "/admin",
		icon: "bi-speedometer2",
		end: true,
	},
	{
		label: "Quản lý cửa hàng",
		path: "/admin/shops",
		icon: "bi-shop",
	},
	{
		label: "Quản lý danh mục",
		path: "/admin/categories",
		icon: "bi-grid",
	},
	{
		label: "Quản lý sản phẩm",
		path: "/admin/products",
		icon: "bi-box-seam",
	},
	{
		label: "Quản lý AI Model",
		path: "/admin/models",
		icon: "bi-cpu",
	},
	{
		label: "Quản lý gói AI",
		path: "/admin/packages",
		icon: "bi-stars",
	},
	{
		label: "Đăng ký gói AI",
		path: "/admin/subscriptions",
		icon: "bi-card-checklist",
	},
	{
		label: "Quản lý thanh toán",
		path: "/admin/payments",
		icon: "bi-wallet2",
	},
	{
		label: "Quản lý đánh giá",
		path: "/admin/reviews",
		icon: "bi-star",
	},
];

export const AdminLayout = () => {
	return (
		<ManagementLayout
			title="Kênh quản trị"
			homePath="/"
			menuItems={menuItems}
		/>
	);
};
