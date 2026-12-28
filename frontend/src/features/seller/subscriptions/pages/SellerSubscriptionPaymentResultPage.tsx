import { Link, useParams } from "react-router";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

import { sellerSubscriptionApi } from "../api/sellerSubscriptionApi";
import { useAuth } from "../../../auth/context/AuthContext";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import { getApiError } from "../../../../shared/utils/getApiError";

export const SellerSubscriptionPaymentResultPage = () => {
	const { shopId, id } = useParams();
	const { user } = useAuth();
	const queryClient = useQueryClient();

	const subscriptionQuery = useQuery({
		queryKey: ["seller-ai-payment", user?.userId, shopId, id],

		queryFn: () => sellerSubscriptionApi.getSubscriptionById(shopId!, id!),

		enabled: Boolean(shopId && id),

		refetchOnMount: "always",

		refetchInterval: (query) =>
			query.state.data?.status === "PendingPayment" ? 3000 : false,
	});

	const subscription = subscriptionQuery.data;

	const paymentMutation = useMutation({
		mutationFn: async () => {
			const result = await sellerSubscriptionApi.createPaymentLink(
				shopId!,
				id!,
			);

			const checkoutUrl = result.payment?.checkoutUrl;

			if (!checkoutUrl) {
				throw new Error("Không tìm thấy liên kết thanh toán.");
			}

			const url = new URL(checkoutUrl);

			if (url.protocol !== "https:" || url.hostname !== "pay.payos.vn") {
				throw new Error("Liên kết thanh toán không hợp lệ.");
			}

			return checkoutUrl;
		},

		onSuccess: (checkoutUrl) => {
			window.location.assign(checkoutUrl);
		},
	});

	const cancelMutation = useMutation({
		mutationFn: () => sellerSubscriptionApi.cancelSubscription(shopId!, id!),

		onSuccess: async () => {
			await Promise.all([
				subscriptionQuery.refetch(),

				queryClient.invalidateQueries({
					queryKey: ["seller-ai-current", shopId],
				}),

				queryClient.invalidateQueries({
					queryKey: ["seller-ai-subscriptions", shopId],
				}),
			]);
		},
	});

	const isBusy = paymentMutation.isPending || cancelMutation.isPending;

	if (!shopId || !id) {
		return (
			<div className="alert alert-danger m-3">
				Thông tin đăng ký không hợp lệ.
			</div>
		);
	}

	if (subscriptionQuery.isPending) {
		return <div className="p-3">Đang tải thông tin thanh toán...</div>;
	}

	if (subscriptionQuery.isError || !subscription) {
		return (
			<div className="alert alert-danger m-3">
				{subscriptionQuery.isError
					? getApiError(subscriptionQuery.error)
					: "Không tìm thấy đăng ký gói AI."}
			</div>
		);
	}

	const isPaid = subscription.payment?.status === "Paid";

	const isPending =
		subscription.status === "PendingPayment" &&
		subscription.payment?.status === "Pending";

	const isCancelled = subscription.status === "Cancelled";

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid">
					<h1 className="fs-3">Thanh toán gói AI</h1>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					<div className="card card-primary card-outline">
						<div className="card-body">
							<h4>{subscription.packageName}</h4>

							<hr />

							<p>Mã đăng ký: #{subscription.id}</p>

							<p>Cửa hàng: {subscription.shopName}</p>

							<p>Số lượt AI: {subscription.totalCredits}</p>

							<p>Thời hạn: {subscription.durationDays} ngày</p>

							<p>
								Số tiền:{" "}
								<strong className="text-primary fs-5">
									{formatCurrency(subscription.price ?? 0)}
								</strong>
							</p>

							<hr />

							{isPaid && (
								<div className="alert alert-success">
									<i className="bi bi-check-circle me-2" />
									Thanh toán thành công.
									{subscription.status === "Active" &&
										" Gói AI đã được kích hoạt."}
								</div>
							)}

							{isCancelled && (
								<div className="alert alert-secondary">
									Đăng ký gói AI đã bị hủy.
								</div>
							)}

							{isPending && (
								<div className="alert alert-warning">
									Đang chờ xác nhận thanh toán từ PayOS. Hệ thống sẽ tự động cập
									nhật trạng thái.
								</div>
							)}

							{!isPaid && !isPending && !isCancelled && (
								<div className="alert alert-secondary">
									Trạng thái: {subscription.status}
								</div>
							)}

							{paymentMutation.isError && (
								<div className="alert alert-danger">
									{getApiError(paymentMutation.error)}
								</div>
							)}

							{cancelMutation.isError && (
								<div className="alert alert-danger">
									{getApiError(cancelMutation.error)}
								</div>
							)}

							<div className="d-flex flex-wrap gap-2">
								{isPending &&
									subscription.payment?.paymentOrderCode != null && (
										<>
											<button
												className="btn btn-primary"
												disabled={isBusy}
												onClick={() => paymentMutation.mutate()}
											>
												<i className="bi bi-qr-code me-2" />
												{paymentMutation.isPending
													? "Đang xử lý..."
													: "Thanh toán qua VietQR"}
											</button>

											<button
												className="btn btn-outline-secondary"
												disabled={subscriptionQuery.isFetching}
												onClick={() => subscriptionQuery.refetch()}
											>
												Kiểm tra thanh toán
											</button>

											{subscription.payment?.checkoutUrl && (
												<button
													className="btn btn-outline-danger"
													disabled={isBusy}
													onClick={() => {
														if (
															window.confirm(
																"Bạn đã hủy thanh toán trên PayOS?",
															)
														) {
															cancelMutation.mutate();
														}
													}}
												>
													Xác nhận đã hủy thanh toán
												</button>
											)}
										</>
									)}

								<Link to="/seller/subscriptions" className="btn btn-secondary">
									Quay lại quản lý gói AI
								</Link>
							</div>
						</div>
					</div>
				</div>
			</div>
		</>
	);
};
