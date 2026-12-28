import { createBrowserRouter, Navigate } from "react-router";
import { MainLayout } from "../layouts/MainLayout";
import { HomePage } from "../features/home/pages/HomePage";
import { ProductsPage } from "../features/products/pages/ProductsPage";
import { ProductDetailPage } from "../features/products/pages/ProductDetailPage";
import { LoginPage } from "../features/auth/pages/LoginPage";
import { RegisterPage } from "../features/auth/pages/RegisterPage";
import { ProtectedRoute } from "../features/auth/components/ProtectedRoute";
import { CartPage } from "../features/cart/pages/CartPage";
import { CheckoutPage } from "../features/checkout/pages/CheckoutPage";
import { OrdersPage } from "../features/orders/pages/OrdersPage";
import { SellerLayout } from "../layouts/SellerLayout";
import { SellerDashboardPage } from "../features/seller/dashboard/SellerDashboardPage";
import { SellerShopsPage } from "../features/seller/shops/pages/SellerShopsPage";
import { SellerProductsPage } from "../features/seller/products/pages/SellerProductsPage";
import { SellerProductFormPage } from "../features/seller/products/pages/SellerProductFormPage";
import { SellerOrdersPage } from "../features/seller/orders/pages/SellerOrdersPage";
import { SellerOrderDetailPage } from "../features/seller/orders/pages/SellerOrderDetailPage";
import { SellerSubscriptionsPage } from "../features/seller/subscriptions/pages/SellerSubscriptionsPage";
import { SellerPaymentsPage } from "../features/seller/payments/pages/SellerPaymentsPage";
import { SellerReviewsPage } from "../features/seller/reviews/pages/SellerReviewsPage";
import { AdminLayout } from "../layouts/AdminLayout";
import { AdminDashboardPage } from "../features/admin/dashboard/AdminDashboardPage";
import { AdminShopsPage } from "../features/admin/shops/pages/AdminShopsPage";
import { AdminCategoriesPage } from "../features/admin/categories/pages/AdminCategoriesPage";
import { AdminProductsPage } from "../features/admin/products/pages/AdminProductsPage";
import { AdminAIModelsPage } from "../features/admin/models/pages/AdminAIModelsPage";
import { AdminAIPackagesPage } from "../features/admin/packages/pages/AdminAIPackagesPage";
import { AdminAISubscriptionsPage } from "../features/admin/subscriptions/pages/AdminAISubscriptionsPage";
import { AdminPaymentsPage } from "../features/admin/payments/pages/AdminPaymentsPage";
import { AdminReviewsPage } from "../features/admin/reviews/pages/AdminReviewsPage";
import { AccountLayout } from "../layouts/AccountLayout";
import { ProfilePage } from "../features/users/pages/ProfilePage";
import { AddressesPage } from "../features/users/pages/AddressesPage";
import { TryOnHistoryPage } from "../features/users/pages/TryOnHistoryPage";
import { OrderDetailPage } from "../features/orders/pages/OrderDetailPage";
import { ShopDetailPage } from "../features/shops/pages/ShopDetailPage";
import { ShopApplyPage } from "../features/seller/shops/pages/ShopApplyPage";
import { CheckoutPaymentResultPage } from "../features/checkout/pages/CheckoutPaymentResultPage";
import { SellerSubscriptionPaymentResultPage } from "../features/seller/subscriptions/pages/SellerSubscriptionPaymentResultPage";

export const router = createBrowserRouter([
	{
		path: "/",
		element: <MainLayout />,
		children: [
			{
				index: true,
				element: <HomePage />,
			},
			{
				path: "products",
				element: <ProductsPage />,
			},
			{
				path: "products/:id",
				element: <ProductDetailPage />,
			},
			{
				element: <ProtectedRoute />,
				children: [
					{
						path: "cart",
						element: <CartPage />,
					},
					{
						path: "checkout",
						element: <CheckoutPage />,
					},
					{
						path: "checkout/payment-result/:id",
						element: <CheckoutPaymentResultPage />,
					},
					{
						element: <AccountLayout />,
						children: [
							{
								path: "account",
								element: <Navigate to="/account/profile" replace />,
							},
							{
								path: "account/profile",
								element: <ProfilePage />,
							},
							{
								path: "account/addresses",
								element: <AddressesPage />,
							},
							{
								path: "account/try-on-history",
								element: <TryOnHistoryPage />,
							},
							{
								path: "orders",
								element: <OrdersPage />,
							},
							{
								path: "orders/:id",
								element: <OrderDetailPage />,
							},
						],
					},
					{
						path: "shops/:id",
						element: <ShopDetailPage />,
					},
				],
			},
			{
				path: "login",
				element: <LoginPage />,
			},
			{
				path: "register",
				element: <RegisterPage />,
			},
			{
				element: <ProtectedRoute roles={["Customer", "Seller"]} />,
				children: [
					{
						path: "shops/apply",
						element: <ShopApplyPage />,
					},
				],
			},
		],
	},
	{
		element: <ProtectedRoute roles={["Seller"]} />,
		children: [
			{
				path: "/seller",
				element: <SellerLayout />,
				children: [
					{
						index: true,
						element: <SellerDashboardPage />,
					},
					{
						path: "shops",
						element: <SellerShopsPage />,
					},
					{
						path: "products",
						element: <SellerProductsPage />,
					},
					{
						path: "products/new",
						element: <SellerProductFormPage />,
					},
					{
						path: "products/:id",
						element: <SellerProductFormPage />,
					},
					{
						path: "orders",
						element: <SellerOrdersPage />,
					},
					{
						path: "orders/:id",
						element: <SellerOrderDetailPage />,
					},
					{
						path: "subscriptions",
						element: <SellerSubscriptionsPage />,
					},
					{
						path: "subscriptions/payment-result/:shopId/:id",
						element: <SellerSubscriptionPaymentResultPage />,
					},
					{
						path: "payments",
						element: <SellerPaymentsPage />,
					},
					{
						path: "reviews",
						element: <SellerReviewsPage />,
					},
				],
			},
		],
	},
	{
		element: <ProtectedRoute roles={["Admin"]} />,
		children: [
			{
				path: "/admin",
				element: <AdminLayout />,
				children: [
					{
						index: true,
						element: <AdminDashboardPage />,
					},
					{
						path: "shops",
						element: <AdminShopsPage />,
					},
					{
						path: "categories",
						element: <AdminCategoriesPage />,
					},
					{
						path: "products",
						element: <AdminProductsPage />,
					},
					{
						path: "models",
						element: <AdminAIModelsPage />,
					},
					{
						path: "packages",
						element: <AdminAIPackagesPage />,
					},
					{
						path: "subscriptions",
						element: <AdminAISubscriptionsPage />,
					},
					{
						path: "payments",
						element: <AdminPaymentsPage />,
					},
					{
						path: "reviews",
						element: <AdminReviewsPage />,
					},
				],
			},
		],
	},
]);
