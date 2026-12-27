import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";

import { adminPaymentApi } from "../api/adminPaymentApi";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import {
	getOrderStatusLabel,
	getPaymentStatusLabel,
} from "../../../orders/utils/orderStatus";

const formatDate = (date?: string | null) => {
	return date ? new Date(date).toLocaleString("vi-VN") : "—";
};

export const AdminPaymentsPage = () => {
	const [page, setPage] = useState(1);
	const [status, setStatus] = useState("");
	const [method, setMethod] = useState("");

	const [selectedId, setSelectedId] = useState<string | null>(null);

	const paymentsQuery = useQuery({
		queryKey: ["admin-payments", page, status, method],

		queryFn: () =>
			adminPaymentApi.getPayments({
				Page: page,
				PageSize: 10,
				Status: status === "" ? undefined : Number(status),
				Method: method === "" ? undefined : Number(method),
			}),
	});

	const detailQuery = useQuery({
		queryKey: ["admin-payment-detail", selectedId],
		queryFn: () => adminPaymentApi.getPaymentById(selectedId!),
		enabled: selectedId !== null,
	});

	const data = paymentsQuery.data;
	const payment = detailQuery.data;

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Quản lý thanh toán</h3>

			<div className="card card-outline card-primary">
				<div className="card-header">
					<div className="row g-2">
						<div className="col-md-4">
							<select
								className="form-select"
								value={status}
								onChange={(e) => {
									setStatus(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả trạng thái</option>
								<option value="0">Chờ thanh toán</option>
								<option value="1">Đã thanh toán</option>
								<option value="2">Thất bại</option>
								<option value="3">Đã hủy</option>
								<option value="4">Chờ hoàn tiền</option>
								<option value="5">Đã hoàn tiền</option>
							</select>
						</div>

						<div className="col-md-4">
							<select
								className="form-select"
								value={method}
								onChange={(e) => {
									setMethod(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả phương thức</option>
								<option value="0">COD</option>
								<option value="1">PayOS</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{paymentsQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : paymentsQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải dữ liệu thanh toán.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>Mã thanh toán</th>
									<th>Đơn hàng</th>
									<th>Khách hàng</th>
									<th>Cửa hàng</th>
									<th>Phương thức</th>
									<th>Số tiền</th>
									<th>Trạng thái</th>
									<th>Ngày tạo</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((item) => (
									<tr key={item.id}>
										<td>#{item.id}</td>
										<td>#{item.orderId}</td>

										<td>
											<strong>{item.customerFullName}</strong>

											<div className="small text-muted">
												{item.customerEmail}
											</div>
										</td>

										<td>{item.shopName}</td>

										<td>
											<span className="badge text-bg-light">{item.method}</span>
										</td>

										<td className="fw-semibold">
											{formatCurrency(item.amount ?? 0)}
										</td>

										<td>
											<span
												className={`badge ${
													item.status === "Paid"
														? "text-bg-success"
														: item.status === "Pending"
															? "text-bg-warning"
															: "text-bg-secondary"
												}`}
											>
												{getPaymentStatusLabel(item.status ?? "")}
											</span>
										</td>

										<td>{formatDate(item.createdAt)}</td>

										<td>
											<button
												className="btn btn-sm btn-outline-primary"
												onClick={() => setSelectedId(String(item.id))}
											>
												Chi tiết
											</button>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={9} className="text-center py-4">
											Không có giao dịch thanh toán.
										</td>
									</tr>
								)}
							</tbody>
						</table>
					)}
				</div>

				<div className="card-footer d-flex justify-content-end align-items-center gap-2">
					<button
						className="btn btn-sm btn-outline-secondary"
						disabled={!data?.hasPreviousPage}
						onClick={() => setPage((p) => p - 1)}
					>
						Trước
					</button>

					<span>
						Trang {page}/{Math.max(1, Number(data?.totalPages ?? 0))}
					</span>

					<button
						className="btn btn-sm btn-outline-secondary"
						disabled={!data?.hasNextPage}
						onClick={() => setPage((p) => p + 1)}
					>
						Sau
					</button>
				</div>
			</div>

			{/* Modal chi tiết thanh toán */}
			<Modal
				show={selectedId !== null}
				onHide={() => setSelectedId(null)}
				size="lg"
				centered
			>
				<Modal.Header closeButton>
					<Modal.Title>Chi tiết thanh toán</Modal.Title>
				</Modal.Header>

				<Modal.Body>
					{detailQuery.isPending ? (
						<p>Đang tải...</p>
					) : detailQuery.isError ? (
						<p className="text-danger">Không thể tải chi tiết thanh toán.</p>
					) : (
						payment && (
							<>
								<h5>Thông tin giao dịch</h5>

								<table className="table table-bordered">
									<tbody>
										<tr>
											<th>Mã thanh toán</th>
											<td>#{payment.id}</td>
										</tr>

										<tr>
											<th>Mã đơn hàng</th>
											<td>#{payment.orderId}</td>
										</tr>

										<tr>
											<th>Mã Checkout</th>
											<td>#{payment.checkoutId}</td>
										</tr>

										<tr>
											<th>Cửa hàng</th>
											<td>{payment.shopName}</td>
										</tr>

										<tr>
											<th>Khách hàng</th>
											<td>{payment.customerFullName}</td>
										</tr>

										<tr>
											<th>Email</th>
											<td>{payment.customerEmail}</td>
										</tr>

										<tr>
											<th>Phương thức</th>
											<td>{payment.method}</td>
										</tr>

										<tr>
											<th>Trạng thái thanh toán</th>
											<td>{getPaymentStatusLabel(payment.status ?? "")}</td>
										</tr>

										<tr>
											<th>Trạng thái đơn hàng</th>
											<td>{getOrderStatusLabel(payment.orderStatus ?? "")}</td>
										</tr>

										<tr>
											<th>Ngày tạo</th>
											<td>{formatDate(payment.createdAt)}</td>
										</tr>

										<tr>
											<th>Ngày thanh toán</th>
											<td>{formatDate(payment.paidAt)}</td>
										</tr>
									</tbody>
								</table>

								<h5>Chi tiết số tiền</h5>

								<div className="d-flex justify-content-between mb-2">
									<span>Tiền hàng</span>

									<span>{formatCurrency(payment.subtotal ?? 0)}</span>
								</div>

								<div className="d-flex justify-content-between mb-2">
									<span>Phí vận chuyển</span>

									<span>{formatCurrency(payment.shippingFee ?? 0)}</span>
								</div>

								<hr />

								<div className="d-flex justify-content-between">
									<strong>Tổng thanh toán</strong>

									<h4 className="text-primary">
										{formatCurrency(payment.amount ?? 0)}
									</h4>
								</div>

								{payment.cancellationReason && (
									<div className="alert alert-danger mt-3">
										Lý do hủy đơn hàng: {payment.cancellationReason}
									</div>
								)}
							</>
						)
					)}
				</Modal.Body>

				<Modal.Footer>
					<Button variant="secondary" onClick={() => setSelectedId(null)}>
						Đóng
					</Button>
				</Modal.Footer>
			</Modal>
		</div>
	);
};
