import { Container, Button, Alert } from "react-bootstrap";
import { Link, useNavigate } from "react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";

import { useCart } from "../hooks/useCart";
import { updateCartItem, removeCartItem } from "../api/cartApi";

import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/cart.css";
import { useState } from "react";

export const CartPage = () => {
	const queryClient = useQueryClient();
	const { data: cart, isPending, isError } = useCart();

	const refreshCart = () => {
		return queryClient.invalidateQueries({
			queryKey: ["cart"],
		});
	};

	const updateMutation = useMutation({
		mutationFn: ({ id, quantity }: { id: number | string; quantity: number }) =>
			updateCartItem(id, { quantity }),

		onSuccess: refreshCart,
	});

	const removeMutation = useMutation({
		mutationFn: removeCartItem,
		onSuccess: refreshCart,
	});

	const isUpdating = updateMutation.isPending || removeMutation.isPending;

	const navigate = useNavigate();

	const [selectedIds, setSelectedIds] = useState<string[]>([]);

	if (isPending) {
		return <Container className="py-4">Đang tải giỏ hàng...</Container>;
	}

	if (isError) {
		return <Container className="py-4">Không thể tải giỏ hàng.</Container>;
	}

	const shops = cart?.shops ?? [];

	const availableIds = shops
		.flatMap((shop) => shop.items ?? [])
		.filter((item) => item.isAvailable && item.id != null)
		.map((item) => String(item.id));

	const allSelected =
		availableIds.length > 0 &&
		availableIds.every((id) => selectedIds.includes(id));

	const selectedItems = shops
		.flatMap((shop) => shop.items ?? [])
		.filter(
			(item) =>
				item.isAvailable &&
				item.id != null &&
				selectedIds.includes(String(item.id)),
		);

	const selectedTotal = selectedItems.reduce(
		(total, item) => total + Number(item.totalPrice ?? 0),
		0,
	);

	const handleSelectItem = (id: string) => {
		setSelectedIds((previous) =>
			previous.includes(id)
				? previous.filter((itemId) => itemId !== id)
				: [...previous, id],
		);
	};

	const handleSelectAll = () => {
		setSelectedIds(allSelected ? [] : availableIds);
	};

	const handleCheckout = () => {
		const params = new URLSearchParams();

		selectedItems.forEach((item) => {
			params.append("item", String(item.id));
		});

		navigate(`/checkout?${params.toString()}`);
	};

	return (
		<Container className="cart-page py-4">
			<h3>Giỏ hàng</h3>

			{shops.length > 0 && (
				<div className="cart-table-header">
					<span className="cart-table-header__product">Sản phẩm</span>

					<span>Đơn giá</span>
					<span>Số lượng</span>
					<span>Thành tiền</span>
					<span>Thao tác</span>
				</div>
			)}

			{shops.length === 0 && (
				<div className="cart-empty">
					<p>Giỏ hàng của bạn đang trống.</p>

					<Link to="/products">Tiếp tục mua sắm</Link>
				</div>
			)}

			{updateMutation.isError && (
				<Alert variant="danger">{getApiError(updateMutation.error)}</Alert>
			)}

			{removeMutation.isError && (
				<Alert variant="danger">{getApiError(removeMutation.error)}</Alert>
			)}

			{shops.map((shop) => (
				<section key={shop.shopId} className="cart-shop">
					<h5 className="cart-shop__name">{shop.shopName}</h5>

					{(shop.items ?? []).map((item) => {
						const quantity = Number(item.quantity ?? 1);
						const stock = Number(item.stockQuantity ?? 0);

						return (
							<div key={item.id} className="cart-item">
								<input
									type="checkbox"
									className="form-check-input"
									aria-label={`Chọn ${item.productName}`}
									checked={
										Boolean(item.isAvailable) &&
										selectedIds.includes(String(item.id))
									}
									disabled={!item.isAvailable || item.id == null}
									onChange={() => handleSelectItem(String(item.id))}
								/>

								<div className="cart-item__media">
									{item.imageUrl ? (
										<img
											src={item.imageUrl}
											alt={item.productName}
											className="cart-item__image"
										/>
									) : (
										<div className="cart-item__placeholder">
											<i className="bi bi-image" />
										</div>
									)}
								</div>

								<div className="cart-item__info">
									<Link to={`/products/${item.productId}`}>
										{item.productName}
									</Link>

									<p>
										Phân loại: {item.color}, {item.size}
									</p>

									{!item.isAvailable && (
										<small className="text-danger">
											{item.unavailableReason || "Sản phẩm không khả dụng"}
										</small>
									)}
								</div>

								<div className="cart-item__price">
									{formatCurrency(item.unitPrice ?? 0)}
								</div>

								<div className="cart-quantity">
									<button
										disabled={isUpdating || !item.id || quantity <= 1}
										onClick={() => {
											if (item.id) {
												updateMutation.mutate({
													id: item.id,
													quantity: quantity - 1,
												});
											}
										}}
									>
										−
									</button>

									<span>{quantity}</span>

									<button
										disabled={
											isUpdating ||
											!item.id ||
											!item.isAvailable ||
											quantity >= stock
										}
										onClick={() => {
											if (item.id) {
												updateMutation.mutate({
													id: item.id,
													quantity: quantity + 1,
												});
											}
										}}
									>
										+
									</button>
								</div>

								<strong className="cart-item__total">
									{formatCurrency(item.totalPrice ?? 0)}
								</strong>

								<Button
									variant="outline-danger"
									size="sm"
									disabled={isUpdating || !item.id}
									onClick={() => {
										if (item.id) {
											removeMutation.mutate(item.id);
										}
									}}
								>
									Xóa
								</Button>
							</div>
						);
					})}
				</section>
			))}

			{shops.length > 0 && (
				<div className="cart-summary">
					<label className="cart-summary__select">
						<input
							type="checkbox"
							className="form-check-input"
							checked={allSelected}
							disabled={availableIds.length === 0 || isUpdating}
							onChange={handleSelectAll}
						/>

						<span>Chọn tất cả ({availableIds.length})</span>
					</label>

					<div className="cart-summary__amount">
						<span>Tổng tiền hàng ({selectedItems.length} sản phẩm):</span>

						<strong>{formatCurrency(selectedTotal)}</strong>
					</div>

					<Button
						className="cart-checkout-btn"
						disabled={selectedItems.length === 0 || isUpdating}
						onClick={handleCheckout}
					>
						Mua hàng
					</Button>
				</div>
			)}
		</Container>
	);
};
