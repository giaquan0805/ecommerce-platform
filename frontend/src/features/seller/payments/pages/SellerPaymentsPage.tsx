import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";

import { sellerPaymentApi } from "../api/sellerPaymentApi";
import { useSellerShop } from "../../context/SellerShopContext";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import {
	getPaymentStatusLabel,
	getOrderStatusLabel,
} from "../../../orders/utils/orderStatus";

export const SellerPaymentsPage = () => {
	const { shopId } = useSellerShop();

	if (!shopId) return <div className="p-3">Vui lòng chọn cửa hàng.</div>;

	return <PaymentContent key={shopId} shopId={shopId} />;
};

const PaymentContent = ({ shopId }: { shopId: string }) => {
	const [page, setPage] = useState(1);
	const [status, setStatus] = useState("");
	const [selectedId, setSelectedId] = useState<string | null>(null);

	const paymentsQuery = useQuery({
		queryKey: ["seller-payments", shopId, page, status],
		queryFn: () =>
			sellerPaymentApi.getPayments(shopId, {
				Page: page,
				PageSize: 10,
				Status: status === "" ? undefined : Number(status),
			}),
	});

	const detailQuery = useQuery({
		queryKey: ["seller-payment-detail", shopId, selectedId],
		queryFn: () => sellerPaymentApi.getPaymentById(shopId, selectedId!),
		enabled: selectedId !== null,
	});

	const data = paymentsQuery.data;
	const detail = detailQuery.data;

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Quản lý thanh toán</h3>

			<div className="card card-outline card-primary">
				<div className="card-header">
					<div style={{ maxWidth: 250 }}>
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
				</div>

				<div className="card-body p-0 table-responsive">
					{paymentsQuery.isPending ? (
						<div className="p-3">Đang tải...</div>
					) : paymentsQuery.isError ? (
						<div className="p-3 text-danger">
							Không thể tải danh sách thanh toán.
						</div>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>Mã thanh toán</th>
									<th>Đơn hàng</th>
									<th>Phương thức</th>
									<th>Số tiền</th>
									<th>Trạng thái</th>
									<th>Ngày tạo</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((payment) => (
									<tr key={payment.id}>
										<td>#{payment.id}</td>
										<td>#{payment.orderId}</td>
										<td>{payment.method}</td>
										<td>{formatCurrency(payment.amount ?? 0)}</td>
										<td>
											<span
												className={`badge ${
													payment.status === "Paid"
														? "text-bg-success"
														: "text-bg-secondary"
												}`}
											>
												{getPaymentStatusLabel(payment.status ?? "")}
											</span>
										</td>
										<td>
											{payment.createdAt
												? new Date(payment.createdAt).toLocaleString("vi-VN")
												: "—"}
										</td>
										<td>
											<button
												className="btn btn-sm btn-outline-primary"
												onClick={() => setSelectedId(String(payment.id))}
											>
												Chi tiết
											</button>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={7} className="text-center py-4">
											Chưa có giao dịch thanh toán.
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

			<Modal
				show={selectedId !== null}
				onHide={() => setSelectedId(null)}
				centered
			>
				<Modal.Header closeButton>
					<Modal.Title>Chi tiết thanh toán</Modal.Title>
				</Modal.Header>

				<Modal.Body>
					{detailQuery.isPending ? (
						<p>Đang tải...</p>
					) : detailQuery.isError ? (
						<p className="text-danger">Không thể tải chi tiết.</p>
					) : (
						detail && (
							<>
								<p>Mã thanh toán: #{detail.id}</p>
								<p>Mã đơn hàng: #{detail.orderId}</p>
								<p>Phương thức: {detail.method}</p>
								<p>Trạng thái: {getPaymentStatusLabel(detail.status ?? "")}</p>
								<p>Đơn hàng: {getOrderStatusLabel(detail.orderStatus ?? "")}</p>

								<hr />

								<p>Tiền hàng: {formatCurrency(detail.subtotal ?? 0)}</p>
								<p>Phí vận chuyển: {formatCurrency(detail.shippingFee ?? 0)}</p>
								<p className="fw-bold">
									Tổng thanh toán: {formatCurrency(detail.amount ?? 0)}
								</p>
								<p>
									Ngày thanh toán:{" "}
									{detail.paidAt
										? new Date(detail.paidAt).toLocaleString("vi-VN")
										: "Chưa thanh toán"}
								</p>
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
