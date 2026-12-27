import { useQuery } from "@tanstack/react-query";

import { adminDashboardApi } from "./api/adminDashboardApi";
import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getOrderStatusLabel } from "../../orders/utils/orderStatus";

export const AdminDashboardPage = () => {
	const dashboardQuery = useQuery({
		queryKey: ["admin-dashboard"],
		queryFn: adminDashboardApi.getDashboard,
	});

	if (dashboardQuery.isPending) {
		return <div className="p-3">Đang tải thống kê...</div>;
	}

	if (dashboardQuery.isError || !dashboardQuery.data) {
		return (
			<div className="p-3 text-danger">Không thể tải dữ liệu thống kê.</div>
		);
	}

	const data = dashboardQuery.data;

	const maxSales = Math.max(
		1,
		...(data.monthlySales ?? []).map((item) => Number(item.amount ?? 0)),
	);

	const stats = [
		{
			label: "Tổng người dùng",
			value: data.totalUsers ?? 0,
			description: "Tài khoản trên hệ thống",
			color: "primary",
			icon: "bi-people",
		},
		{
			label: "Tổng cửa hàng",
			value: data.totalShops ?? 0,
			description: `${data.activeShops ?? 0} cửa hàng hoạt động`,
			color: "success",
			icon: "bi-shop",
		},
		{
			label: "Tổng sản phẩm",
			value: data.totalProducts ?? 0,
			description: "Sản phẩm trên hệ thống",
			color: "warning",
			icon: "bi-box-seam",
		},
		{
			label: "Tổng đơn hàng",
			value: data.totalOrders ?? 0,
			description: "Đơn hàng trên hệ thống",
			color: "info",
			icon: "bi-cart",
		},
		{
			label: "Cửa hàng chờ duyệt",
			value: data.pendingShops ?? 0,
			description: "Yêu cầu cần xử lý",
			color: "danger",
			icon: "bi-shop-window",
		},
		{
			label: "Tiền đơn hàng đã thanh toán",
			value: formatCurrency(data.totalPaidOrderAmount ?? 0),
			description: "Tổng giá trị thanh toán đơn hàng",
			color: "success",
			icon: "bi-wallet2",
		},
		{
			label: "Giá trị gói AI đã xác nhận",
			value: formatCurrency(data.totalAIPackageRevenue ?? 0),
			description: "Bao gồm giao dịch mô phỏng",
			color: "primary",
			icon: "bi-credit-card",
		},
		{
			label: "Yêu cầu thử đồ",
			value: data.totalTryOnRequests ?? 0,
			description: `${data.successfulTryOnRequests ?? 0} lượt thành công`,
			color: "info",
			icon: "bi-stars",
		},
	];

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-4">Tổng quan hệ thống</h3>

			<div className="row">
				{stats.map((stat) => (
					<div key={stat.label} className="col-xl-3 col-md-6 col-12">
						<div className={`small-box text-bg-${stat.color}`}>
							<div className="inner">
								<h4 className="fw-bold">{stat.value}</h4>

								<p>{stat.label}</p>
							</div>

							<i className={`small-box-icon bi ${stat.icon}`} />

							<div className="small-box-footer py-2">{stat.description}</div>
						</div>
					</div>
				))}
			</div>

			<div className="row">
				<div className="col-lg-8">
					<div className="card card-outline card-primary">
						<div className="card-header">
							Doanh số toàn sàn trong 6 tháng gần nhất
						</div>

						<div className="card-body">
							{(data.monthlySales ?? []).map((sale) => (
								<div className="mb-3" key={sale.month}>
									<div className="d-flex justify-content-between mb-1">
										<span>{sale.month}</span>

										<strong>{formatCurrency(sale.amount ?? 0)}</strong>
									</div>

									<div className="progress" style={{ height: 20 }}>
										<div
											className="progress-bar bg-primary"
											style={{
												width: `${
													(Number(sale.amount ?? 0) / maxSales) * 100
												}%`,
											}}
										/>
									</div>
								</div>
							))}
						</div>
					</div>
				</div>

				<div className="col-lg-4">
					<div className="card card-outline card-success">
						<div className="card-header">Trạng thái đơn hàng</div>

						<div className="card-body">
							{(data.orderStatuses ?? []).map((item) => (
								<div
									key={item.status}
									className="d-flex justify-content-between border-bottom py-2"
								>
									<span>{getOrderStatusLabel(item.status ?? "")}</span>

									<span className="badge text-bg-primary">{item.count}</span>
								</div>
							))}
						</div>
					</div>
				</div>
			</div>
		</div>
	);
};
