import { useQuery } from "@tanstack/react-query";

import { useSellerShop } from "../context/SellerShopContext";
import { sellerDashboardApi } from "./api/sellerDashboardApi";
import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getOrderStatusLabel } from "../../orders/utils/orderStatus";

export const SellerDashboardPage = () => {
	const { shopId } = useSellerShop();

	const dashboardQuery = useQuery({
		queryKey: ["seller-dashboard", shopId],
		queryFn: () => sellerDashboardApi.getDashboard(shopId!),
		enabled: !!shopId,
	});

	if (!shopId) {
		return <div className="p-3">Vui lòng chọn cửa hàng.</div>;
	}

	if (dashboardQuery.isPending) {
		return <div className="p-3">Đang tải thống kê...</div>;
	}

	if (dashboardQuery.isError || !dashboardQuery.data) {
		return (
			<div className="p-3 text-danger">Không thể tải dữ liệu thống kê.</div>
		);
	}

	const data = dashboardQuery.data;
	const aiUsage = data.aiUsage;

	const maxSales = Math.max(
		1,
		...(data.monthlySales ?? []).map((item) => Number(item.amount ?? 0)),
	);

	const stats = [
		{
			label: "Tổng sản phẩm",
			value: data.totalProducts ?? 0,
			description: `${data.activeProducts ?? 0} sản phẩm đang bán`,
			color: "primary",
			icon: "bi-box-seam",
		},
		{
			label: "Tổng đơn hàng",
			value: data.totalOrders ?? 0,
			description: `${data.pendingOrders ?? 0} đơn chờ xử lý`,
			color: "success",
			icon: "bi-cart",
		},
		{
			label: "Tiền đơn hàng đã thanh toán",
			value: formatCurrency(data.totalPaidOrderAmount ?? 0),
			description: `${data.completedOrders ?? 0} đơn hoàn thành`,
			color: "warning",
			icon: "bi-wallet2",
		},
		{
			label: "Yêu cầu thử đồ",
			value: data.totalTryOnRequests ?? 0,
			description: "Tổng số yêu cầu AI Try-On",
			color: "info",
			icon: "bi-stars",
		},
	];

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-1">Tổng quan cửa hàng</h3>

			<p className="text-muted mb-3">{data.shopName}</p>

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
						<div className="card-header">Doanh số 6 tháng gần nhất</div>

						<div className="card-body">
							{(data.monthlySales ?? []).map((sale) => (
								<div className="mb-3" key={sale.month}>
									<div className="d-flex justify-content-between mb-1">
										<span>{sale.month}</span>
										<strong>{formatCurrency(sale.amount ?? 0)}</strong>
									</div>

									<div className="progress" style={{ height: 18 }}>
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
									className="d-flex justify-content-between border-bottom py-2"
									key={item.status}
								>
									<span>{getOrderStatusLabel(item.status ?? "")}</span>
									<span className="badge text-bg-primary">{item.count}</span>
								</div>
							))}
						</div>
					</div>
				</div>
			</div>

			<div className="card card-outline card-info">
				<div className="card-header">
					<i className="bi bi-stars me-2" />
					Thống kê sử dụng AI
				</div>

				<div className="card-body">
					{aiUsage ? (
						<>
							<h5>{aiUsage.packageName}</h5>

							<div className="row text-center py-3">
								<div className="col-6 col-md-3">
									<h3>{aiUsage.totalCredits}</h3>
									<p className="text-muted">Tổng lượt</p>
								</div>

								<div className="col-6 col-md-3">
									<h3>{aiUsage.usedCredits}</h3>
									<p className="text-muted">Đã sử dụng</p>
								</div>

								<div className="col-6 col-md-3">
									<h3>{aiUsage.reservedCredits}</h3>
									<p className="text-muted">Đang xử lý</p>
								</div>

								<div className="col-6 col-md-3">
									<h3 className="text-success">{aiUsage.remainingCredits}</h3>
									<p className="text-muted">Còn lại</p>
								</div>
							</div>

							<div className="progress mb-3" style={{ height: 18 }}>
								<div
									className="progress-bar bg-success"
									style={{
										width: `${Math.min(
											100,
											(Number(aiUsage.usedCredits ?? 0) /
												Math.max(1, Number(aiUsage.totalCredits ?? 0))) *
												100,
										)}%`,
									}}
								/>
							</div>

							<p className="mb-0">
								Ngày hết hạn:{" "}
								{aiUsage.endDate
									? new Date(aiUsage.endDate).toLocaleDateString("vi-VN")
									: "—"}
							</p>
						</>
					) : (
						<p className="text-muted mb-0">
							Cửa hàng chưa có gói AI đang hoạt động.
						</p>
					)}
				</div>
			</div>
		</div>
	);
};
