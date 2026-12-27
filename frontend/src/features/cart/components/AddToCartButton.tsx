import { Button, Alert } from "react-bootstrap";
import { FiShoppingCart } from "react-icons/fi";
import { useNavigate, useLocation } from "react-router";

import { useAuth } from "../../auth/context/AuthContext";
import { useAddCartItem } from "../hooks/useAddCartItem";
import { getApiError } from "../../../shared/utils/getApiError";
import { useState, type ReactNode } from "react";

type AddToCartButtonProps = {
	variantId?: number | string;
	stockQuantity: number;
	secondaryAction?: ReactNode;
};

export const AddToCartButton = ({
	variantId,
	stockQuantity,
	secondaryAction,
}: AddToCartButtonProps) => {
	const { isAuthenticated } = useAuth();

	const navigate = useNavigate();
	const location = useLocation();

	const addMutation = useAddCartItem();

	const [requestedQuantity, setRequestedQuantity] = useState(1);

	const quantity = Math.min(requestedQuantity, Math.max(1, stockQuantity));

	const handleAddToCart = () => {
		if (!isAuthenticated) {
			navigate("/login", {
				state: {
					from: location.pathname + location.search,
				},
			});

			return;
		}

		if (!variantId || stockQuantity <= 0) {
			return;
		}

		addMutation.mutate({
			variantId,
			quantity,
		});
	};

	return (
		<div>
			{stockQuantity > 0 && (
				<div className="product-quantity">
					<span>Số lượng</span>

					<div className="product-quantity__control">
						<button
							type="button"
							aria-label="Giảm số lượng"
							disabled={quantity <= 1 || addMutation.isPending}
							onClick={() => setRequestedQuantity(quantity - 1)}
						>
							−
						</button>

						<span>{quantity}</span>

						<button
							type="button"
							aria-label="Tăng số lượng"
							disabled={quantity >= stockQuantity || addMutation.isPending}
							onClick={() => setRequestedQuantity(quantity + 1)}
						>
							+
						</button>
					</div>

					<small className="text-muted">{stockQuantity} sản phẩm có sẵn</small>
				</div>
			)}

			<div className="product-action-buttons">
				<Button
					className="fashion-btn-primary"
					onClick={handleAddToCart}
					disabled={!variantId || stockQuantity <= 0 || addMutation.isPending}
				>
					<FiShoppingCart className="me-2" />

					{stockQuantity <= 0
						? "Hết hàng"
						: addMutation.isPending
							? "Đang thêm..."
							: "Thêm vào giỏ hàng"}
				</Button>
				{secondaryAction}
			</div>

			{addMutation.isSuccess && (
				<Alert variant="success" className="mt-3">
					Đã thêm sản phẩm vào giỏ hàng.
				</Alert>
			)}

			{addMutation.isError && (
				<Alert variant="danger" className="mt-3">
					{getApiError(addMutation.error)}
				</Alert>
			)}
		</div>
	);
};
