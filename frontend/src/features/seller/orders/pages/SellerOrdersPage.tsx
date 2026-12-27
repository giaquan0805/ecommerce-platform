import { useState } from "react";
import { Link } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { sellerOrderApi } from "../api/sellerOrderApi";
import { useSellerShop } from "../../context/SellerShopContext";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import {
	getOrderStatusLabel,
	getPaymentStatusLabel,
} from "../../../orders/utils/orderStatus";

export const SellerOrdersPage = () => {
	const { shopId, isLoading } = useSellerShop();

	const [page, setPage] = useState(1);
	const [status, setStatus] = useState("");

	const { data, isPending, isError } = useQuery({
		queryKey: ["seller-orders", shopId, page, status],

		queryFn: () =>
			sellerOrderApi.getOrders(shopId!, {
				Page: page,
				PageSize: 10,
				Status: status === "" ? undefined : Number(status),
			}),

		enabled: Boolean(shopId),
	});

	const orders = data?.items ?? [];

	if (isLoading) {
		return <div className="p-3">Đang tải cửa hàng...</div>;
	}

	if (!shopId) {
		return (
			<div className="alert alert-warning m-3">Vui lòng chọn cửa hàng.</div>
		);
	}

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid">
					<h1 className="mb-0 fs-3">Quản lý đơn hàng</h1>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					<div className="card">
						<div className="card-header">
							<div className="d-flex justify-content-between align-items-center">
								<h3 className="card-title">
									Danh sách đơn hàng ({data?.totalCount ?? 0})
								</h3>

								<select
									className="form-select"
									style={{ maxWidth: 220 }}
									value={status}
									onChange={(e) => {
										setStatus(e.target.value);
										setPage(1);
									}}
								>
									<option value="">Tất cả trạng thái</option>
									<option value="0">Chờ xác nhận</option>
									<option value="1">Đã xác nhận</option>
									<option value="2">Đang giao hàng</option>
									<option value="5">Đã giao hàng</option>
									<option value="3">Hoàn thành</option>
									<option value="4">Đã hủy</option>
								</select>
							</div>
						</div>

						<div className="card-body table-responsive p-0">
							{isPending ? (
								<div className="p-3">Đang tải đơn hàng...</div>
							) : isError ? (
								<div className="p-3 text-danger">
									Không thể tải danh sách đơn hàng.
								</div>
							) : orders.length === 0 ? (
								<div className="p-3">Không có đơn hàng.</div>
							) : (
								<table className="table table-hover align-middle mb-0">
									<thead>
										<tr>
											<th>Mã đơn hàng</th>
											<th>Ngày đặt</th>
											<th>Số lượng</th>
											<th>Tổng tiền</th>
											<th>Thanh toán</th>
											<th>Trạng thái</th>
											<th>Thao tác</th>
										</tr>
									</thead>

									<tbody>
										{orders.map((order) => (
											<tr key={order.id}>
												<td>
													<strong>#{order.id}</strong>
												</td>

												<td>
													{order.createdAt
														? new Date(order.createdAt).toLocaleString("vi-VN")
														: "—"}
												</td>

												<td>{order.totalQuantity}</td>

												<td>{formatCurrency(order.totalAmount ?? 0)}</td>

												<td>
													<div>{order.paymentMethod}</div>

													<span
														className={`badge text-bg-${
															order.paymentStatus === "Paid"
																? "success"
																: "secondary"
														}`}
													>
														{getPaymentStatusLabel(order.paymentStatus ?? "")}
													</span>
												</td>

												<td>
													<span
														className={`badge text-bg-${
															order.status === "Completed" ||
															order.status === "Delivered"
																? "success"
																: order.status === "Cancelled"
																	? "danger"
																	: order.status === "Pending"
																		? "warning"
																		: "primary"
														}`}
													>
														{getOrderStatusLabel(order.status ?? "")}
													</span>
												</td>

												<td>
													<Link
														className="btn btn-sm btn-primary"
														to={`/seller/orders/${order.id}?shopId=${shopId}`}
													>
														Chi tiết
													</Link>
												</td>
											</tr>
										))}
									</tbody>
								</table>
							)}
						</div>

						<div className="card-footer d-flex justify-content-end align-items-center gap-2">
							<button
								className="btn btn-sm btn-outline-secondary"
								disabled={!data?.hasPreviousPage || isPending}
								onClick={() => setPage((prev) => prev - 1)}
							>
								Trước
							</button>

							<span>
								Trang {page}/{Math.max(1, Number(data?.totalPages ?? 0))}
							</span>

							<button
								className="btn btn-sm btn-outline-secondary"
								disabled={!data?.hasNextPage || isPending}
								onClick={() => setPage((prev) => prev + 1)}
							>
								Sau
							</button>
						</div>
					</div>
				</div>
			</div>
		</>
	);
};
