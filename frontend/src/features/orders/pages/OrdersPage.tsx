import { useState } from "react";
import { Container, Button, Badge, Alert } from "react-bootstrap";

import { Link } from "react-router";
import { useQuery } from "@tanstack/react-query";

import { getOrders } from "../api/orderApi";
import { useAuth } from "../../auth/context/AuthContext";

import {
	getOrderStatusLabel,
	getPaymentStatusLabel,
} from "../utils/orderStatus";

import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/orders.css";

export const OrdersPage = () => {
	const [page, setPage] = useState(1);
	const { user } = useAuth();

	const { data, isPending, isError, error } = useQuery({
		queryKey: ["orders", user?.userId, page],
		queryFn: () => getOrders(page),
		refetchOnMount: "always",
	});

	const orders = data?.items ?? [];

	return (
		<Container className="py-4">
			<h3>Đơn mua</h3>

			{isPending && <p>Đang tải đơn hàng...</p>}

			{isError && <Alert variant="danger">{getApiError(error)}</Alert>}

			{!isPending && !isError && orders.length === 0 && (
				<div className="order-card text-center">
					<p>Bạn chưa có đơn hàng.</p>

					<Link to="/products">Tiếp tục mua sắm</Link>
				</div>
			)}

			{orders.map((order) => (
				<section key={order.id} className="order-card">
					<div className="order-card__header">
						<strong>{order.shopName}</strong>

						<Badge bg="secondary">{getOrderStatusLabel(order.status)}</Badge>
					</div>

					<div className="py-3">
						<p>Mã đơn hàng: #{order.id}</p>

						<p>Số lượng sản phẩm: {order.totalQuantity}</p>

						<p>Phương thức thanh toán: {order.paymentMethod}</p>

						<p>Thanh toán: {getPaymentStatusLabel(order.paymentStatus)}</p>

						<p className="mb-0">
							Ngày đặt:{" "}
							{order.createdAt
								? new Date(order.createdAt).toLocaleString("vi-VN")
								: ""}
						</p>
					</div>

					<div className="order-card__footer">
						<strong className="order-total">
							{formatCurrency(order.totalAmount ?? 0)}
						</strong>

						<Link
							to={`/orders/${order.id}`}
							className="btn btn-outline-secondary"
						>
							Xem chi tiết
						</Link>

						{order.paymentMethod === "PayOS" &&
							order.paymentStatus === "Pending" &&
							order.status === "Pending" &&
							order.checkoutId != null && (
								<Link
									to={`/checkout/payment-result/${order.checkoutId}`}
									className="btn btn-success"
								>
									Tiếp tục thanh toán
								</Link>
							)}
					</div>
				</section>
			))}

			{Number(data?.totalPages ?? 0) > 1 && (
				<div className="product-pagination">
					<Button
						variant="outline-secondary"
						disabled={page <= 1}
						onClick={() => setPage(page - 1)}
					>
						Trước
					</Button>

					<span>
						{page} / {data?.totalPages}
					</span>

					<Button
						variant="outline-secondary"
						disabled={!data?.hasNextPage}
						onClick={() => setPage(page + 1)}
					>
						Sau
					</Button>
				</div>
			)}
		</Container>
	);
};
