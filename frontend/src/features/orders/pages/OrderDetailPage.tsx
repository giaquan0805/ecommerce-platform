import { useState } from "react";
import { Container, Button, Alert, Form, Badge } from "react-bootstrap";

import { Link, useParams } from "react-router";

import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

import { getOrderById, cancelOrder, completeOrder } from "../api/orderApi";

import {
	getOrderStatusLabel,
	getPaymentStatusLabel,
} from "../utils/orderStatus";

import { useAuth } from "../../auth/context/AuthContext";
import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/orders.css";
import { OrderItemReviewButton } from "../../reviews/components/OrderItemReviewButton";

export const OrderDetailPage = () => {
	const { id } = useParams();
	const { user } = useAuth();
	const queryClient = useQueryClient();

	const [showCancel, setShowCancel] = useState(false);
	const [reason, setReason] = useState("");

	const {
		data: order,
		isPending,
		isError,
		error,
	} = useQuery({
		queryKey: ["orders", user?.userId, "detail", id],
		queryFn: () => getOrderById(id!),
		enabled: Boolean(id),
		refetchOnMount: "always",
	});

	const refreshOrders = async () => {
		await Promise.all([
			queryClient.invalidateQueries({
				queryKey: ["orders"],
			}),

			queryClient.invalidateQueries({
				queryKey: ["products"],
			}),

			queryClient.invalidateQueries({
				queryKey: ["product-detail"],
			}),

			queryClient.invalidateQueries({
				queryKey: ["cart"],
			}),

			queryClient.invalidateQueries({
				queryKey: ["mix-match"],
			}),
		]);
	};

	const cancelMutation = useMutation({
		mutationFn: () =>
			cancelOrder(id!, {
				reason: reason.trim(),
			}),

		onSuccess: async () => {
			setShowCancel(false);
			setReason("");
			await refreshOrders();
		},
	});

	const completeMutation = useMutation({
		mutationFn: () => completeOrder(id!),
		onSuccess: refreshOrders,
	});

	const isUpdating = cancelMutation.isPending || completeMutation.isPending;

	const handleComplete = () => {
		if (window.confirm("Bạn xác nhận đã nhận được đơn hàng?")) {
			completeMutation.mutate();
		}
	};

	if (isPending) {
		return <Container className="py-4">Đang tải đơn hàng...</Container>;
	}

	if (isError || !order) {
		return (
			<Container className="py-4">
				<Alert variant="danger">
					{isError ? getApiError(error) : "Không tìm thấy đơn hàng."}
				</Alert>
			</Container>
		);
	}

	return (
		<Container className="py-4">
			<Link to="/orders">← Quay lại đơn mua</Link>

			{/* Thông tin đơn hàng */}

			<section className="order-card">
				<div className="order-card__header">
					<h5 className="mb-0">Đơn hàng #{order.id}</h5>

					<Badge bg="secondary">{getOrderStatusLabel(order.status)}</Badge>
				</div>

				<div className="pt-3">
					<p>Cửa hàng: {order.shopName}</p>

					<p>Thanh toán: {order.paymentMethod}</p>

					<p className="mb-0">
						Trạng thái thanh toán: {getPaymentStatusLabel(order.paymentStatus)}
					</p>
				</div>
			</section>

			{/* Địa chỉ nhận hàng */}

			<section className="order-card">
				<h5>Địa chỉ nhận hàng</h5>

				<p>{order.receiverName}</p>
				<p>{order.receiverPhone}</p>
				<p className="mb-0">{order.shippingAddress}</p>
			</section>

			{/* Danh sách sản phẩm */}

			<section className="order-card">
				<h5>Sản phẩm</h5>

				{(order.items ?? []).map((item) => (
					<div key={item.id} className="order-item">
						{item.productImageUrl && (
							<img src={item.productImageUrl} alt={item.productName} />
						)}

						<div className="flex-grow-1">
							<Link to={`/products/${item.productId}`}>{item.productName}</Link>

							<p className="text-muted mb-1">
								{item.color} - {item.size}
							</p>

							<span>Số lượng: {item.quantity}</span>
						</div>

						<div className="d-flex flex-column align-items-end gap-2">
							<strong>{formatCurrency(item.totalPrice ?? 0)}</strong>

							<OrderItemReviewButton item={item} />
						</div>
					</div>
				))}

				<div className="order-price-summary">
					<p>Tiền hàng: {formatCurrency(order.subtotal ?? 0)}</p>

					<p>Phí vận chuyển: {formatCurrency(order.shippingFee ?? 0)}</p>

					<h4 className="order-total">
						Tổng tiền: {formatCurrency(order.totalAmount ?? 0)}
					</h4>
				</div>
			</section>

			{/* Lịch sử trạng thái */}

			<section className="order-card">
				<h5>Lịch sử đơn hàng</h5>

				{(order.statusHistories ?? []).map((history) => (
					<div key={history.id} className="order-history">
						<strong>{getOrderStatusLabel(history.newStatus)}</strong>

						<p className="text-muted mb-1">
							{history.changedAt
								? new Date(history.changedAt).toLocaleString("vi-VN")
								: ""}
						</p>

						{history.note && <p className="mb-0">{history.note}</p>}
					</div>
				))}
			</section>

			{/* Thao tác đơn hàng */}

			<section className="order-card">
				{cancelMutation.isError && (
					<Alert variant="danger">{getApiError(cancelMutation.error)}</Alert>
				)}

				{completeMutation.isError && (
					<Alert variant="danger">{getApiError(completeMutation.error)}</Alert>
				)}

				{order.paymentMethod === "PayOS" &&
					order.status === "Pending" &&
					order.paymentStatus === "Pending" &&
					order.checkoutId != null && (
						<Link
							to={`/checkout/payment-result/${order.checkoutId}`}
							className="btn btn-success"
						>
							<i className="bi bi-qr-code me-2" />
							Tiếp tục thanh toán
						</Link>
					)}

				{order.paymentMethod === "COD" &&
					order.status === "Pending" &&
					order.paymentStatus === "Pending" && (
						<Button
							variant="outline-danger"
							disabled={isUpdating}
							onClick={() => setShowCancel(!showCancel)}
						>
							Hủy đơn hàng
						</Button>
					)}

				{showCancel &&
					order.paymentMethod === "COD" &&
					order.status === "Pending" &&
					order.paymentStatus === "Pending" && (
						<Form
							className="mt-3"
							onSubmit={(event) => {
								event.preventDefault();
								cancelMutation.mutate();
							}}
						>
							<Form.Group className="mb-3">
								<Form.Label>Lý do hủy đơn hàng</Form.Label>

								<Form.Control
									as="textarea"
									rows={3}
									maxLength={500}
									value={reason}
									required
									onChange={(event) => setReason(event.target.value)}
									disabled={isUpdating}
								/>
							</Form.Group>

							<Button
								type="submit"
								variant="danger"
								disabled={!reason.trim() || isUpdating}
							>
								Xác nhận hủy đơn
							</Button>
						</Form>
					)}

				{order.status === "Delivered" && order.paymentStatus === "Paid" && (
					<Button
						className="auth-submit"
						disabled={isUpdating}
						onClick={handleComplete}
					>
						Đã nhận được hàng
					</Button>
				)}

				{order.status === "Cancelled" && (
					<p className="text-danger mb-0">
						Lý do hủy: {order.cancellationReason}
					</p>
				)}

				{order.status === "Completed" && (
					<Alert variant="success" className="mb-0">
						Đơn hàng đã hoàn thành.
					</Alert>
				)}
			</section>
		</Container>
	);
};
