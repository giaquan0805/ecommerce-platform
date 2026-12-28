import { useState, useRef } from "react";
import { Container, Button, Form, Alert } from "react-bootstrap";
import { Link, Navigate, useSearchParams } from "react-router";

import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

import { useAuth } from "../../auth/context/AuthContext";
import { AddressForm } from "../../users/components/AddressForm";

import { previewCheckout, createCheckout } from "../api/checkoutApi";

import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/checkout.css";
import { userAddressApi } from "../../users/api/userAddressApi";

export const CheckoutPage = () => {
	const { user } = useAuth();

	const queryClient = useQueryClient();
	const [searchParams] = useSearchParams();

	const cartItemIds = [
		...new Set(
			searchParams.getAll("item").filter((id) => /^[1-9][0-9]*$/.test(id)),
		),
	];

	const [selectedAddressId, setSelectedAddressId] = useState("");

	const [showAddressForm, setShowAddressForm] = useState(false);

	const [paymentMethod, setPaymentMethod] = useState<0 | 1>(0);

	const requestIdentity = useRef<{
		fingerprint: string;
		key: string;
	} | null>(null);

	const addressQuery = useQuery({
		queryKey: ["user-addresses", user?.userId],
		queryFn: userAddressApi.getAddresses,
		enabled: !!user?.userId,
	});

	const addresses = addressQuery.data ?? [];

	const addressId =
		selectedAddressId ||
		String(
			addresses.find((address) => address.isDefault)?.id ??
				addresses[0]?.id ??
				"",
		);

	const orderMutation = useMutation({
		mutationFn: createCheckout,
		retry: false,

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["cart"],
			});

			queryClient.invalidateQueries({
				queryKey: ["orders"],
			});
		},
	});

	const previewQuery = useQuery({
		queryKey: ["checkout-preview", user?.userId, cartItemIds, addressId],

		queryFn: () =>
			previewCheckout({
				cartItemIds,
				addressId,
			}),

		enabled:
			cartItemIds.length > 0 && Boolean(addressId) && !orderMutation.isSuccess,

		retry: false,
		staleTime: 0,
	});

	const preview = previewQuery.data;

	const handlePlaceOrder = () => {
		if (!preview?.previewHash || preview.totalAmount == null || !addressId) {
			return;
		}

		const fingerprint = JSON.stringify({
			addressId,
			cartItemIds,
			previewHash: preview.previewHash,
			totalAmount: preview.totalAmount,
			paymentMethod,
		});

		if (requestIdentity.current?.fingerprint !== fingerprint) {
			requestIdentity.current = {
				fingerprint,
				key: crypto.randomUUID(),
			};
		}

		orderMutation.mutate({
			cartItemIds,
			addressId,
			paymentMethod,
			expectedTotalAmount: preview.totalAmount,
			previewHash: preview.previewHash,
			idempotencyKey: requestIdentity.current.key,
		});
	};

	// Đặt hàng thành công

	if (orderMutation.isSuccess) {
		if (
			orderMutation.data.paymentMethod === "PayOS" &&
			orderMutation.data.id != null
		) {
			return (
				<Navigate
					to={`/checkout/payment-result/${orderMutation.data.id}`}
					replace
				/>
			);
		}
		return (
			<Container className="py-4">
				<Alert variant="success">
					<h4>Đặt hàng thành công!</h4>

					<p>Mã checkout: {orderMutation.data.id}</p>

					<p>
						Tổng tiền: {formatCurrency(orderMutation.data.totalAmount ?? 0)}
					</p>

					<p>Số đơn hàng: {orderMutation.data.totalOrders ?? 0}</p>

					{(orderMutation.data.orders ?? []).map((order) => (
						<p key={order.id}>
							Đơn hàng #{order.id} - {order.shopName}
						</p>
					))}

					<Link to="/orders" className="btn btn-outline-success me-3">
						Xem đơn hàng
					</Link>

					<Link to="/products">Tiếp tục mua sắm</Link>
				</Alert>
			</Container>
		);
	}

	if (cartItemIds.length === 0) {
		return (
			<Container className="py-4">
				<Alert variant="warning">
					Bạn chưa chọn sản phẩm để thanh toán.{" "}
					<Link to="/cart">Quay lại giỏ hàng</Link>
				</Alert>
			</Container>
		);
	}

	return (
		<Container className="checkout-page py-4">
			<h3>Thanh toán</h3>

			{/* Địa chỉ giao hàng */}

			<section className="checkout-section checkout-address">
				<h5>
					<i className="bi bi-geo-alt me-2" />
					Địa chỉ nhận hàng
				</h5>

				{addressQuery.isPending && <p>Đang tải địa chỉ...</p>}

				{addressQuery.isError && (
					<Alert variant="danger">Không thể tải địa chỉ.</Alert>
				)}

				{addresses.length > 0 && (
					<Form.Select
						value={addressId}
						disabled={orderMutation.isPending}
						onChange={(event) => {
							setSelectedAddressId(event.target.value);
							orderMutation.reset();
						}}
					>
						{addresses.map((address) => (
							<option key={address.id} value={String(address.id)}>
								{address.receiverName} - {address.receiverPhone} -{" "}
								{address.addressLine}, {address.ward}, {address.province}
							</option>
						))}
					</Form.Select>
				)}

				<Button
					variant="outline-secondary"
					className="checkout-outline-btn mt-3"
					disabled={orderMutation.isPending}
					onClick={() => setShowAddressForm(!showAddressForm)}
				>
					<i
						className={`bi ${showAddressForm ? "bi-x-lg" : "bi-plus-lg"} me-2`}
					/>

					{showAddressForm ? "Đóng biểu mẫu" : "Thêm địa chỉ mới"}
				</Button>

				{(showAddressForm ||
					(addressQuery.isSuccess && addresses.length === 0)) && (
					<div className="mt-4">
						<AddressForm
							onCreated={(address) => {
								setSelectedAddressId(String(address.id ?? ""));

								setShowAddressForm(false);
							}}
						/>
					</div>
				)}
			</section>

			{/* Checkout Preview */}

			{addressId && previewQuery.isFetching && (
				<p className="mt-3">Đang tính toán đơn hàng...</p>
			)}

			{previewQuery.isError && (
				<Alert variant="danger" className="mt-3">
					{getApiError(previewQuery.error)}
				</Alert>
			)}

			{preview && (
				<>
					{(preview.shops ?? []).map((shop) => (
						<section key={shop.shopId} className="checkout-section">
							<h5>{shop.shopName}</h5>

							{(shop.items ?? []).map((item) => (
								<div key={item.cartItemId} className="checkout-item">
									{item.imageUrl && (
										<img src={item.imageUrl} alt={item.productName} />
									)}

									<div className="flex-grow-1">
										<strong>{item.productName}</strong>

										<p className="text-muted mb-0">
											{item.color} - {item.size}
										</p>

										<span>Số lượng: {item.quantity}</span>
									</div>

									<strong className="checkout-item-price">
										{formatCurrency(item.totalPrice ?? 0)}
									</strong>
								</div>
							))}

							<hr />

							<p className="text-end mb-0">
								Phí vận chuyển: {formatCurrency(shop.shippingFee ?? 0)}
							</p>
						</section>
					))}

					{/* Payment Method */}

					<section className="checkout-section">
						<h5>Phương thức thanh toán</h5>

						<div className="checkout-payment-methods">
							<Form.Check
								type="radio"
								id="payment-cod"
								name="paymentMethod"
								label="Thanh toán khi nhận hàng (COD)"
								checked={paymentMethod === 0}
								disabled={orderMutation.isPending}
								onChange={() => setPaymentMethod(0)}
							/>

							<Form.Check
								type="radio"
								id="payment-payos"
								name="paymentMethod"
								label="Thanh toán trực tuyến qua VietQR"
								checked={paymentMethod === 1}
								disabled={orderMutation.isPending}
								onChange={() => setPaymentMethod(1)}
							/>

							{paymentMethod === 1 && (
								<small className="text-muted">
									Quét mã QR bằng ứng dụng ngân hàng để thanh toán.
								</small>
							)}
						</div>
					</section>

					{/* Order Summary */}

					<section className="checkout-section">
						<div className="checkout-summary">
							<h5>Chi tiết thanh toán</h5>

							<div className="checkout-summary__row">
								<span>Tổng tiền hàng</span>

								<strong>{formatCurrency(preview.subtotal ?? 0)}</strong>
							</div>

							<div className="checkout-summary__row">
								<span>Phí vận chuyển</span>

								<strong>{formatCurrency(preview.totalShippingFee ?? 0)}</strong>
							</div>

							<div className="checkout-summary__total">
								<span>Tổng thanh toán</span>

								<strong className="checkout-total">
									{formatCurrency(preview.totalAmount ?? 0)}
								</strong>
							</div>

							{orderMutation.isError && (
								<Alert variant="danger">
									{getApiError(orderMutation.error)}

									<Button variant="link" onClick={() => previewQuery.refetch()}>
										Cập nhật lại thông tin đơn hàng
									</Button>
								</Alert>
							)}

							<Button
								className="checkout-submit"
								disabled={
									orderMutation.isPending ||
									previewQuery.isFetching ||
									previewQuery.isError
								}
								onClick={handlePlaceOrder}
							>
								{orderMutation.isPending
									? "Đang đặt hàng..."
									: paymentMethod === 1
										? "Đặt hàng và thanh toán"
										: "Đặt hàng"}
							</Button>
						</div>
					</section>
				</>
			)}
		</Container>
	);
};
