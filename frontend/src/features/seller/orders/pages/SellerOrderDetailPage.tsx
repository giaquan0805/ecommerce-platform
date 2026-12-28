import { useState, type FormEvent } from "react";
import { Link, useParams } from "react-router";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { sellerOrderApi } from "../api/sellerOrderApi";
import { useSellerShop } from "../../context/SellerShopContext";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import { getApiError } from "../../../../shared/utils/getApiError";
import {
	getOrderStatusLabel,
	getPaymentStatusLabel,
} from "../../../orders/utils/orderStatus";

export const SellerOrderDetailPage = () => {
	const { id } = useParams();
	const { shopId, isLoading } = useSellerShop();

	const queryClient = useQueryClient();

	const [showCancelForm, setShowCancelForm] = useState(false);
	const [reason, setReason] = useState("");
	const [message, setMessage] = useState("");
	const [error, setError] = useState("");

	const {
		data: order,
		isPending,
		isError,
	} = useQuery({
		queryKey: ["seller-order", shopId, id],

		queryFn: () => sellerOrderApi.getOrderById(shopId!, id!),

		enabled: Boolean(shopId && id),
	});

	const mutation = useMutation({
		mutationFn: (action: () => Promise<void>) => action(),

		onSuccess: async () => {
			await queryClient.invalidateQueries();

			setMessage("Cập nhật đơn hàng thành công.");
			setError("");
			setShowCancelForm(false);
			setReason("");
		},

		onError: (error) => {
			setMessage("");
			setError(getApiError(error));
		},
	});

	if (isLoading) {
		return <div className="p-3">Đang tải cửa hàng...</div>;
	}

	if (!shopId || !id) {
		return (
			<div className="alert alert-warning m-3">
				Thông tin đơn hàng không hợp lệ.
			</div>
		);
	}

	if (isPending) {
		return <div className="p-3">Đang tải đơn hàng...</div>;
	}

	if (isError || !order) {
		return (
			<div className="alert alert-danger m-3">
				Không thể tải thông tin đơn hàng.
			</div>
		);
	}

	const isBusy = mutation.isPending;

	const isCOD = order.paymentMethod === "COD";

	const isPayOS = order.paymentMethod === "PayOS";

	const canProcess =
		(isCOD && order.paymentStatus === "Pending") ||
		(isPayOS && order.paymentStatus === "Paid");

	const canCancel =
		isCOD &&
		order.paymentStatus === "Pending" &&
		(order.status === "Pending" || order.status === "Confirmed");

	const executeAction = (action: () => Promise<void>) => {
		setError("");
		setMessage("");
		mutation.mutate(action);
	};

	const handleDeliver = () => {
		const confirmationMessage = isCOD
			? "Xác nhận đơn hàng đã giao thành công và đã thu tiền COD?"
			: "Xác nhận đơn hàng đã giao thành công?";

		if (window.confirm(confirmationMessage)) {
			executeAction(() => sellerOrderApi.deliverOrder(shopId, id));
		}
	};

	const handleCancel = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		if (!reason.trim()) {
			setError("Vui lòng nhập lý do hủy đơn hàng.");
			return;
		}

		if (window.confirm("Bạn có chắc muốn hủy đơn hàng này?")) {
			executeAction(() =>
				sellerOrderApi.cancelOrder(shopId, id, {
					reason: reason.trim(),
				}),
			);
		}
	};

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid d-flex justify-content-between align-items-center">
					<h1 className="mb-0 fs-3">Chi tiết đơn hàng #{order.id}</h1>

					<Link
						to={`/seller/orders?shopId=${shopId}`}
						className="btn btn-outline-secondary"
					>
						<i className="bi bi-arrow-left me-2"></i>
						Quay lại
					</Link>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					{message && <div className="alert alert-success">{message}</div>}

					{error && <div className="alert alert-danger">{error}</div>}

					{/* Trạng thái và xử lý đơn hàng */}
					<div className="card card-primary card-outline">
						<div className="card-header">
							<h3 className="card-title">Trạng thái đơn hàng</h3>
						</div>

						<div className="card-body">
							<div className="d-flex justify-content-between align-items-center gap-3 flex-wrap">
								<div>
									<strong>Trạng thái:</strong>

									<span className="badge text-bg-primary ms-2">
										{getOrderStatusLabel(order.status ?? "")}
									</span>

									<div className="mt-2">
										Thanh toán:{" "}
										{getPaymentStatusLabel(order.paymentStatus ?? "")}
									</div>
								</div>

								<div className="d-flex flex-wrap gap-2">
									{canProcess && order.status === "Pending" && (
										<button
											className="btn btn-primary"
											disabled={isBusy || showCancelForm}
											onClick={() =>
												executeAction(() =>
													sellerOrderApi.confirmOrder(shopId, id),
												)
											}
										>
											Xác nhận đơn hàng
										</button>
									)}

									{canProcess && order.status === "Confirmed" && (
										<button
											className="btn btn-primary"
											disabled={isBusy || showCancelForm}
											onClick={() =>
												executeAction(() =>
													sellerOrderApi.shipOrder(shopId, id),
												)
											}
										>
											Bắt đầu giao hàng
										</button>
									)}

									{canProcess && order.status === "Shipping" && (
										<button
											className="btn btn-success"
											disabled={isBusy}
											onClick={handleDeliver}
										>
											Xác nhận đã giao hàng
										</button>
									)}

									{canCancel && !showCancelForm && (
										<button
											className="btn btn-outline-danger"
											disabled={isBusy}
											onClick={() => setShowCancelForm(true)}
										>
											Hủy đơn hàng
										</button>
									)}
								</div>
							</div>

							{showCancelForm && canCancel && (
								<form
									className="border rounded p-3 mt-3"
									onSubmit={handleCancel}
								>
									<label className="form-label">Lý do hủy đơn hàng *</label>

									<textarea
										className="form-control mb-3"
										rows={3}
										required
										maxLength={500}
										value={reason}
										disabled={isBusy}
										onChange={(e) => setReason(e.target.value)}
									/>

									<div className="d-flex gap-2">
										<button
											type="submit"
											className="btn btn-danger"
											disabled={isBusy}
										>
											Xác nhận hủy đơn
										</button>

										<button
											type="button"
											className="btn btn-secondary"
											disabled={isBusy}
											onClick={() => setShowCancelForm(false)}
										>
											Quay lại
										</button>
									</div>
								</form>
							)}

							{order.cancellationReason && (
								<div className="alert alert-warning mt-3 mb-0">
									Lý do hủy: {order.cancellationReason}
								</div>
							)}

							{isBusy && (
								<p className="text-secondary mt-3 mb-0">Đang xử lý...</p>
							)}
						</div>
					</div>

					{/* Thông tin người nhận và thanh toán */}
					<div className="row">
						<div className="col-md-6">
							<div className="card">
								<div className="card-header">
									<h3 className="card-title">Thông tin người nhận</h3>
								</div>

								<div className="card-body">
									<p>
										<strong>Họ tên:</strong> {order.receiverName}
									</p>

									<p>
										<strong>Số điện thoại:</strong> {order.receiverPhone}
									</p>

									<p className="mb-0">
										<strong>Địa chỉ:</strong> {order.shippingAddress}
									</p>
								</div>
							</div>
						</div>

						<div className="col-md-6">
							<div className="card">
								<div className="card-header">
									<h3 className="card-title">Thanh toán</h3>
								</div>

								<div className="card-body">
									<p>Phương thức: {order.paymentMethod}</p>

									<p>
										Trạng thái:{" "}
										{getPaymentStatusLabel(order.paymentStatus ?? "")}
									</p>

									<p className="mb-0">
										Ngày đặt:{" "}
										{order.createdAt
											? new Date(order.createdAt).toLocaleString("vi-VN")
											: "—"}
									</p>
								</div>
							</div>
						</div>
					</div>

					{/* Danh sách sản phẩm */}
					<div className="card">
						<div className="card-header">
							<h3 className="card-title">Sản phẩm trong đơn hàng</h3>
						</div>

						<div className="card-body table-responsive p-0">
							<table className="table table-hover align-middle mb-0">
								<thead>
									<tr>
										<th>Sản phẩm</th>
										<th>Phân loại</th>
										<th>Đơn giá</th>
										<th>Số lượng</th>
										<th>Thành tiền</th>
									</tr>
								</thead>

								<tbody>
									{(order.items ?? []).map((item) => (
										<tr key={item.id}>
											<td>
												<div className="d-flex align-items-center gap-3">
													{item.productImageUrl && (
														<img
															src={item.productImageUrl}
															alt={item.productName}
															className="rounded border"
															style={{
																width: 65,
																height: 75,
																objectFit: "cover",
															}}
														/>
													)}

													<div>
														<strong>{item.productName}</strong>

														<div className="small text-secondary">
															SKU: {item.sku}
														</div>
													</div>
												</div>
											</td>

											<td>
												{item.color} / {item.size}
											</td>

											<td>{formatCurrency(item.unitPrice ?? 0)}</td>

											<td>{item.quantity}</td>

											<td>{formatCurrency(item.totalPrice ?? 0)}</td>
										</tr>
									))}
								</tbody>
							</table>
						</div>

						<div className="card-footer text-end">
							<p className="mb-2">
								Tiền hàng: {formatCurrency(order.subtotal ?? 0)}
							</p>

							<p className="mb-2">
								Phí vận chuyển: {formatCurrency(order.shippingFee ?? 0)}
							</p>

							<h5 className="text-danger mb-0">
								Tổng thanh toán: {formatCurrency(order.totalAmount ?? 0)}
							</h5>
						</div>
					</div>

					{/* Lịch sử trạng thái */}
					<div className="card">
						<div className="card-header">
							<h3 className="card-title">Lịch sử trạng thái đơn hàng</h3>
						</div>

						<div className="card-body">
							<ul className="list-group list-group-flush">
								{(order.statusHistories ?? []).map((history) => (
									<li key={history.id} className="list-group-item">
										<div className="d-flex align-items-center gap-2">
											<i className="bi bi-clock-history text-primary"></i>

											<strong>
												{getOrderStatusLabel(history.newStatus ?? "")}
											</strong>
										</div>

										<div className="small text-secondary mt-1">
											{history.changedAt
												? new Date(history.changedAt).toLocaleString("vi-VN")
												: ""}
										</div>

										{history.note && <div className="mt-1">{history.note}</div>}
									</li>
								))}
							</ul>
						</div>
					</div>
				</div>
			</div>
		</>
	);
};
