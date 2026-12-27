import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { adminAISubscriptionApi } from "../api/adminAISubscriptionApi";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import {
	getAISubscriptionStatus,
	getAIPaymentStatus,
} from "../../../../shared/utils/aiSubscriptionStatus";

import type { components } from "../../../../shared/api/schema";

type AIPayment = components["schemas"]["AIPackagePaymentResponse"];

const formatDate = (date?: string | null) => {
	return date ? new Date(date).toLocaleString("vi-VN") : "—";
};

const PaymentBadge = ({ payment }: { payment?: AIPayment | null }) => {
	if (!payment) return <span>—</span>;

	const info = getAIPaymentStatus(payment.status);

	return (
		<span className={`badge text-bg-${info.color}`}>
			{payment.isSimulated && payment.status === "Paid"
				? "Đã xác nhận (thử nghiệm)"
				: info.label}
		</span>
	);
};

export const AdminAISubscriptionsPage = () => {
	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [status, setStatus] = useState("");
	const [paymentStatus, setPaymentStatus] = useState("");

	const [selectedId, setSelectedId] = useState<string | null>(null);

	const [showRejectForm, setShowRejectForm] = useState(false);
	const [reason, setReason] = useState("");

	const subscriptionsQuery = useQuery({
		queryKey: ["admin-ai-subscriptions", page, status, paymentStatus],

		queryFn: () =>
			adminAISubscriptionApi.getSubscriptions({
				Page: page,
				PageSize: 10,
				Status: status === "" ? undefined : Number(status),
				PaymentStatus: paymentStatus === "" ? undefined : Number(paymentStatus),
			}),
	});

	const detailQuery = useQuery({
		queryKey: ["admin-ai-subscription-detail", selectedId],
		queryFn: () => adminAISubscriptionApi.getSubscriptionById(selectedId!),
		enabled: selectedId !== null,
	});

	const actionMutation = useMutation({
		mutationFn: async ({
			id,
			action,
		}: {
			id: string;
			action: "confirm" | "reject";
		}) => {
			if (action === "confirm") {
				await adminAISubscriptionApi.confirmPayment(id);
			} else {
				await adminAISubscriptionApi.rejectPayment(id, reason.trim());
			}
		},

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["admin-ai-subscriptions"],
			});

			queryClient.invalidateQueries({
				queryKey: ["admin-ai-subscription-detail"],
			});

			queryClient.invalidateQueries({
				queryKey: ["admin-dashboard"],
			});

			setPage(1);
			closeModal();
		},
	});

	const closeModal = () => {
		setSelectedId(null);
		setShowRejectForm(false);
		setReason("");
		actionMutation.reset();
	};

	const handleConfirm = () => {
		if (!selectedId) return;

		if (
			window.confirm(
				"Xác nhận thanh toán thử nghiệm và kích hoạt gói AI? Thao tác này không thu tiền thực tế.",
			)
		) {
			actionMutation.mutate({
				id: selectedId,
				action: "confirm",
			});
		}
	};

	const handleReject = () => {
		if (!selectedId || !reason.trim()) return;

		actionMutation.mutate({
			id: selectedId,
			action: "reject",
		});
	};

	const data = subscriptionsQuery.data;
	const subscription = detailQuery.data;

	const canProcess =
		subscription?.status === "PendingPayment" &&
		subscription.payment?.status === "Pending";

	const error = actionMutation.error;

	const errorMessage = isAxiosError(error)
		? error.response?.data?.detail ||
			error.response?.data?.message ||
			"Không thể xử lý yêu cầu."
		: "Không thể xử lý yêu cầu.";

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Quản lý đăng ký gói AI</h3>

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
								<option value="">Tất cả trạng thái gói</option>
								<option value="0">Chờ thanh toán</option>
								<option value="1">Đang hoạt động</option>
								<option value="2">Hết hạn</option>
								<option value="3">Đã hủy</option>
								<option value="4">Hết lượt sử dụng</option>
							</select>
						</div>

						<div className="col-md-4">
							<select
								className="form-select"
								value={paymentStatus}
								onChange={(e) => {
									setPaymentStatus(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả thanh toán</option>
								<option value="0">Chờ xác nhận</option>
								<option value="1">Đã xác nhận</option>
								<option value="2">Đã từ chối</option>
								<option value="3">Đã hủy</option>
								<option value="4">Thất bại</option>
								<option value="5">Chờ hoàn tiền</option>
								<option value="6">Đã hoàn tiền</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{subscriptionsQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : subscriptionsQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải danh sách đăng ký.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>Mã đăng ký</th>
									<th>Cửa hàng</th>
									<th>Gói AI</th>
									<th>Giá</th>
									<th>Lượt đã dùng</th>
									<th>Trạng thái</th>
									<th>Thanh toán</th>
									<th>Ngày đăng ký</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((item) => {
									const info = getAISubscriptionStatus(item.status);

									return (
										<tr key={item.id}>
											<td>#{item.id}</td>

											<td>
												<strong>{item.shopName}</strong>

												<div className="small text-muted">
													{item.ownerFullName}
												</div>
											</td>

											<td>{item.packageName}</td>

											<td>{formatCurrency(item.price ?? 0)}</td>

											<td>
												{item.usedCount ?? 0}/{item.totalCredits ?? 0}
											</td>

											<td>
												<span className={`badge text-bg-${info.color}`}>
													{info.label}
												</span>
											</td>

											<td>
												<PaymentBadge payment={item.payment} />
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
									);
								})}

								{!data?.items?.length && (
									<tr>
										<td colSpan={9} className="text-center py-4">
											Không có đăng ký gói AI.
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

			{/* Modal chi tiết đăng ký */}
			<Modal
				show={selectedId !== null}
				onHide={() => {
					if (!actionMutation.isPending) closeModal();
				}}
				size="lg"
				centered
			>
				<Modal.Header closeButton={!actionMutation.isPending}>
					<Modal.Title>Chi tiết đăng ký gói AI</Modal.Title>
				</Modal.Header>

				<Modal.Body>
					{detailQuery.isPending ? (
						<p>Đang tải...</p>
					) : detailQuery.isError ? (
						<p className="text-danger">Không thể tải chi tiết đăng ký.</p>
					) : (
						subscription && (
							<>
								<h5>Thông tin đăng ký</h5>

								<table className="table table-bordered">
									<tbody>
										<tr>
											<th>Mã đăng ký</th>
											<td>#{subscription.id}</td>
										</tr>

										<tr>
											<th>Cửa hàng</th>
											<td>{subscription.shopName}</td>
										</tr>

										<tr>
											<th>Chủ cửa hàng</th>
											<td>{subscription.ownerFullName}</td>
										</tr>

										<tr>
											<th>Email</th>
											<td>{subscription.ownerEmail}</td>
										</tr>

										<tr>
											<th>Gói AI</th>
											<td>{subscription.packageName}</td>
										</tr>

										<tr>
											<th>Giá</th>
											<td>{formatCurrency(subscription.price ?? 0)}</td>
										</tr>

										<tr>
											<th>Thời hạn</th>
											<td>{subscription.durationDays} ngày</td>
										</tr>

										<tr>
											<th>Trạng thái</th>
											<td>
												{getAISubscriptionStatus(subscription.status).label}
											</td>
										</tr>

										<tr>
											<th>Ngày bắt đầu</th>
											<td>{formatDate(subscription.startDate)}</td>
										</tr>

										<tr>
											<th>Ngày hết hạn</th>
											<td>{formatDate(subscription.endDate)}</td>
										</tr>
									</tbody>
								</table>

								<h5>Thống kê lượt sử dụng</h5>

								<div className="row text-center py-3">
									{[
										{
											label: "Tổng lượt",
											value: subscription.totalCredits,
										},
										{
											label: "Đã sử dụng",
											value: subscription.usedCount,
										},
										{
											label: "Đang xử lý",
											value: subscription.reservedCount,
										},
										{
											label: "Còn lại",
											value: subscription.availableCredits,
										},
									].map((item) => (
										<div key={item.label} className="col-6 col-md-3">
											<h4 className="text-primary">{item.value ?? 0}</h4>
											<small>{item.label}</small>
										</div>
									))}
								</div>

								<hr />

								<h5>Thông tin thanh toán</h5>

								<p>
									Trạng thái: <PaymentBadge payment={subscription.payment} />
								</p>

								<p>
									Số tiền: {formatCurrency(subscription.payment?.amount ?? 0)}
								</p>

								{subscription.payment?.transactionReference && (
									<p className="text-break">
										Mã tham chiếu: {subscription.payment.transactionReference}
									</p>
								)}

								<p>Ngày xác nhận: {formatDate(subscription.payment?.paidAt)}</p>

								<p>Người xác nhận: {subscription.confirmedByFullName || "—"}</p>

								{subscription.payment?.status === "Rejected" &&
									subscription.payment.note && (
										<div className="alert alert-danger">
											Lý do từ chối: {subscription.payment.note}
										</div>
									)}

								{showRejectForm && (
									<div className="mt-3">
										<label className="form-label">Lý do từ chối *</label>

										<textarea
											className="form-control"
											rows={3}
											maxLength={1000}
											value={reason}
											disabled={actionMutation.isPending}
											onChange={(e) => setReason(e.target.value)}
										/>
									</div>
								)}

								{actionMutation.isError && (
									<div className="alert alert-danger mt-3">
										{typeof errorMessage === "string"
											? errorMessage
											: "Không thể xử lý yêu cầu."}
									</div>
								)}
							</>
						)
					)}
				</Modal.Body>

				<Modal.Footer>
					{canProcess && !detailQuery.isError && (
						<>
							{!showRejectForm ? (
								<>
									<Button
										variant="success"
										disabled={actionMutation.isPending}
										onClick={handleConfirm}
									>
										Xác nhận và kích hoạt gói
									</Button>

									<Button
										variant="danger"
										disabled={actionMutation.isPending}
										onClick={() => setShowRejectForm(true)}
									>
										Từ chối
									</Button>
								</>
							) : (
								<>
									<Button
										variant="outline-secondary"
										disabled={actionMutation.isPending}
										onClick={() => {
											setShowRejectForm(false);
											setReason("");
											actionMutation.reset();
										}}
									>
										Hủy từ chối
									</Button>

									<Button
										variant="danger"
										disabled={!reason.trim() || actionMutation.isPending}
										onClick={handleReject}
									>
										Xác nhận từ chối
									</Button>
								</>
							)}
						</>
					)}

					<Button
						variant="secondary"
						disabled={actionMutation.isPending}
						onClick={closeModal}
					>
						Đóng
					</Button>
				</Modal.Footer>
			</Modal>
		</div>
	);
};
