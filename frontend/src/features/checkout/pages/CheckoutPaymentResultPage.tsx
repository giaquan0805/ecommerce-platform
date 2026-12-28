import { Alert, Button, Container } from "react-bootstrap";
import { Link, useParams } from "react-router";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

import {
	getCheckoutById,
	createCheckoutPaymentLink,
	cancelCheckoutPayment,
} from "../api/checkoutApi";

import { useAuth } from "../../auth/context/AuthContext";
import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/checkout.css";

export const CheckoutPaymentResultPage = () => {
	const { id } = useParams();
	const { user } = useAuth();
	const queryClient = useQueryClient();

	const checkoutQuery = useQuery({
		queryKey: ["checkout", user?.userId, id],
		queryFn: () => getCheckoutById(id!),
		enabled: !!id && !!user?.userId,
		refetchInterval: (query) =>
			query.state.data?.paymentTransactionStatus === "Pending" ? 3000 : false,
	});

	const paymentMutation = useMutation({
		mutationFn: async () => {
			const result = await createCheckoutPaymentLink(id!);

			if (!result.checkoutUrl) {
				throw new Error("Không tìm thấy link thanh toán.");
			}

			const url = new URL(result.checkoutUrl);

			if (url.protocol !== "https:" || url.hostname !== "pay.payos.vn") {
				throw new Error("Link thanh toán không hợp lệ.");
			}

			return url.href;
		},

		onSuccess: (url) => {
			window.location.assign(url);
		},
	});

	const cancelMutation = useMutation({
		mutationFn: () => cancelCheckoutPayment(id!),

		onSuccess: async () => {
			await Promise.all([
				checkoutQuery.refetch(),
				queryClient.invalidateQueries({
					queryKey: ["orders"],
				}),
				queryClient.invalidateQueries({
					queryKey: ["products"],
				}),
				queryClient.invalidateQueries({
					queryKey: ["product-detail"],
				}),
			]);
		},
	});

	if (checkoutQuery.isPending) {
		return <Container className="py-4">Đang tải giao dịch...</Container>;
	}

	if (checkoutQuery.isError || !checkoutQuery.data) {
		return (
			<Container className="py-4">
				<Alert variant="danger">
					{checkoutQuery.isError
						? getApiError(checkoutQuery.error)
						: "Không tìm thấy giao dịch."}
				</Alert>
			</Container>
		);
	}

	const checkout = checkoutQuery.data;
	const status = checkout.paymentTransactionStatus;
	const isPending = paymentMutation.isPending || cancelMutation.isPending;

	return (
		<Container className="py-4">
			<section
				className="checkout-section mx-auto text-center"
				style={{ maxWidth: 650 }}
			>
				{status === "Paid" ? (
					<>
						<i className="bi bi-check-circle-fill text-success display-4" />
						<h3 className="mt-3">Thanh toán thành công!</h3>
						<p>Đơn hàng của bạn đã được thanh toán.</p>
					</>
				) : status === "Cancelled" ? (
					<>
						<i className="bi bi-x-circle text-danger display-4" />
						<h3 className="mt-3">Thanh toán đã bị hủy</h3>
						<p>Đơn hàng chưa được thanh toán đã được hủy.</p>
					</>
				) : status === "Pending" ? (
					<>
						<i className="bi bi-qr-code display-4 text-success" />
						<h3 className="mt-3">Chờ thanh toán</h3>
						<p>Thanh toán qua mã QR bằng ứng dụng ngân hàng.</p>
					</>
				) : (
					<h3>Giao dịch không khả dụng</h3>
				)}

				<p>Mã checkout: #{checkout.id}</p>

				<h4 className="checkout-total mb-4">
					{formatCurrency(checkout.totalAmount ?? 0)}
				</h4>

				{paymentMutation.isError && (
					<Alert variant="danger">{getApiError(paymentMutation.error)}</Alert>
				)}

				{cancelMutation.isError && (
					<Alert variant="warning">{getApiError(cancelMutation.error)}</Alert>
				)}

				{status === "Pending" && (
					<div className="d-flex flex-wrap justify-content-center gap-2 mb-3">
						<Button
							className="auth-submit"
							disabled={isPending}
							onClick={() => paymentMutation.mutate()}
						>
							{paymentMutation.isPending
								? "Đang tạo link..."
								: "Thanh toán ngay"}
						</Button>

						<Button
							variant="outline-secondary"
							onClick={() => checkoutQuery.refetch()}
							disabled={isPending}
						>
							Kiểm tra trạng thái
						</Button>

						<Button
							variant="outline-danger"
							disabled={isPending}
							onClick={() => cancelMutation.mutate()}
						>
							Đồng bộ trạng thái hủy
						</Button>
					</div>
				)}

				<div className="d-flex justify-content-center gap-3">
					<Link to="/orders" className="btn btn-outline-success">
						Xem đơn mua
					</Link>

					<Link to="/products" className="btn btn-outline-secondary">
						Tiếp tục mua sắm
					</Link>
				</div>
			</section>
		</Container>
	);
};
