import { useState } from "react";
import { Button, Alert, Form } from "react-bootstrap";
import { Link, useNavigate, useLocation } from "react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";

import { useMixMatch } from "../hooks/useMixMatch";
import { bulkAddCartItems } from "../../cart/api/cartApi";
import { useAuth } from "../../auth/context/AuthContext";

import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/mix-match.css";
import { BsStars } from "react-icons/bs";
import { FiShoppingCart } from "react-icons/fi";

type MixMatchSectionProps = {
	productId: number | string;
	variantId: number | string;
	productName: string;
	productImage?: string;
	sourcePrice: number;
	sourceColor: string;
	sourceSize: string;
};

type GroupSelection = {
	productId: string;
	variantId?: string;
};

const groupNames: Record<string, string> = {
	Top: "Áo",
	Bottom: "Quần",
	Footwear: "Giày dép",
	Bag: "Túi xách",
	Dress: "Váy",
	Outerwear: "Áo khoác",
	Accessory: "Phụ kiện",
};

export const MixMatchSection = ({
	productId,
	variantId,
	productName,
	productImage,
	sourcePrice,
	sourceColor,
	sourceSize,
}: MixMatchSectionProps) => {
	const [selections, setSelections] = useState<Record<string, GroupSelection>>(
		{},
	);

	const { isAuthenticated } = useAuth();

	const navigate = useNavigate();
	const location = useLocation();
	const queryClient = useQueryClient();

	const { data, isPending, isError } = useMixMatch(productId, variantId);

	const bulkMutation = useMutation({
		mutationFn: bulkAddCartItems,
		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["cart"],
			});
		},
	});

	const groups = data?.groups ?? [];

	const choices = groups.flatMap((group) => {
		const groupKey = group.group ?? "";
		const products = group.products ?? [];
		const selection = selections[groupKey];

		const product =
			products.find((item) => String(item.id) === selection?.productId) ??
			products[0];

		if (!product) {
			return [];
		}

		const variants = (product.variants ?? []).filter(
			(variant) => variant.id != null && Number(variant.stockQuantity ?? 0) > 0,
		);

		const variant =
			variants.find((item) => String(item.id) === selection?.variantId) ??
			variants.find((item) => item.color === product.recommendedColor) ??
			variants[0];

		if (!variant || variant.id == null) {
			return [];
		}

		return [
			{
				groupKey,
				products,
				product,
				variants,
				variant,
			},
		];
	});

	const totalPrice =
		sourcePrice +
		choices.reduce(
			(total, choice) => total + Number(choice.variant.price ?? 0),
			0,
		);

	const handleAddOutfit = () => {
		if (!isAuthenticated) {
			navigate("/login", {
				state: {
					from: location.pathname + location.search,
				},
			});

			return;
		}

		bulkMutation.mutate({
			items: [
				{
					variantId,
					quantity: 1,
				},

				...choices.map((choice) => ({
					variantId: choice.variant.id,
					quantity: 1,
				})),
			],
		});
	};

	if (isPending) {
		return (
			<section className="mix-match-section">
				Đang tìm sản phẩm phối đồ...
			</section>
		);
	}

	if (isError) {
		return (
			<section className="mix-match-section">
				Không thể tải gợi ý phối đồ.
			</section>
		);
	}

	if (choices.length === 0) {
		return (
			<section className="mix-match-section">
				<h4 className="mix-match-title">
					<BsStars size={24} />
					AI Mix & Match
				</h4>
				<p className="mb-0">Chưa có sản phẩm phối đồ phù hợp.</p>
			</section>
		);
	}

	return (
		<section className="mix-match-section">
			<div className="mb-4">
				<h4>Mix & Match</h4>
				<p className="text-muted mb-0">
					Gợi ý phối đồ phù hợp với sản phẩm bạn đang xem.
				</p>
			</div>

			<div className="mix-match-grid">
				{/* Sản phẩm đang xem */}

				<div className="mix-match-card mix-match-card--source">
					<h6>Sản phẩm đang xem</h6>

					{productImage && <img src={productImage} alt={productName} />}

					<strong>{productName}</strong>

					<small>
						{sourceColor} - {sourceSize}
					</small>

					<div className="mix-match-price">{formatCurrency(sourcePrice)}</div>
				</div>

				{/* Các sản phẩm được gợi ý */}

				{choices.map((choice) => (
					<div key={choice.groupKey} className="mix-match-card">
						<h6>{groupNames[choice.groupKey] ?? choice.groupKey}</h6>

						<Link to={`/products/${choice.product.id}`}>
							{choice.product.primaryImageUrl && (
								<img
									src={choice.product.primaryImageUrl}
									alt={choice.product.name}
								/>
							)}
						</Link>

						<Form.Select
							size="sm"
							aria-label="Chọn sản phẩm phối đồ"
							value={String(choice.product.id)}
							onChange={(event) => {
								setSelections((previous) => ({
									...previous,
									[choice.groupKey]: {
										productId: event.target.value,
									},
								}));

								bulkMutation.reset();
							}}
						>
							{choice.products.map((product) => (
								<option key={product.id} value={String(product.id)}>
									{product.name}
								</option>
							))}
						</Form.Select>

						<Form.Select
							size="sm"
							aria-label="Chọn biến thể"
							value={String(choice.variant.id)}
							onChange={(event) => {
								setSelections((previous) => ({
									...previous,
									[choice.groupKey]: {
										productId: String(choice.product.id),
										variantId: event.target.value,
									},
								}));

								bulkMutation.reset();
							}}
						>
							{choice.variants.map((variant) => (
								<option key={variant.id} value={String(variant.id)}>
									{variant.color} - {variant.size}
								</option>
							))}
						</Form.Select>

						<div className="mix-match-price">
							{formatCurrency(choice.variant.price ?? 0)}
						</div>
					</div>
				))}
			</div>

			<div className="mix-match-summary">
				<div>
					<span>Tổng tiền hàng ({choices.length + 1} sản phẩm)</span>

					<div className="mix-match-total">{formatCurrency(totalPrice)}</div>
				</div>

				<Button
					className="mix-match-add-button"
					disabled={bulkMutation.isPending}
					onClick={handleAddOutfit}
				>
					<FiShoppingCart className="me-2" />

					{bulkMutation.isPending ? "Đang thêm..." : "Thêm cả bộ vào giỏ hàng"}
				</Button>
			</div>

			{bulkMutation.isSuccess && (
				<Alert variant="success" className="mt-3">
					Đã thêm cả bộ đồ vào giỏ hàng. <Link to="/cart">Xem giỏ hàng</Link>
				</Alert>
			)}

			{bulkMutation.isError && (
				<Alert variant="danger" className="mt-3">
					{getApiError(bulkMutation.error)}
				</Alert>
			)}
		</section>
	);
};
