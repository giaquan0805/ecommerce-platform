import { Link } from "react-router";
import { FiImage } from "react-icons/fi";
import { FaStar } from "react-icons/fa";
import type { ProductListResponse } from "../api/productApi";
import { formatCurrency } from "../../../shared/utils/formatCurrency";

type ProductCardProps = {
	product: ProductListResponse;
};

export const ProductCard = ({ product }: ProductCardProps) => {
	return (
		<Link to={`/products/${product.id}`} className="product-card">
			<div className="product-card__image-wrapper">
				{product.primaryImageUrl ? (
					<img
						src={product.primaryImageUrl}
						alt={product.name}
						className="product-card__image"
						loading="lazy"
					/>
				) : (
					<div className="product-card__placeholder">
						<FiImage size={36} />
					</div>
				)}

				{product.isTryOnEnabled && (
					<span className="product-card__try-on">AI Try-On</span>
				)}
			</div>

			<div className="product-card__content">
				<h4 className="product-card__name">{product.name}</h4>

				<div className="product-card__price">
					{formatCurrency(product.minPrice ?? 0)}
				</div>

				<div className="product-card__rating">
					<FaStar color="#ffb400" />

					{Number(product.averageRating ?? 0).toFixed(1)}

					<span>({product.reviewCount ?? 0})</span>
				</div>

				<div className="product-card__shop">{product.shopName}</div>
			</div>
		</Link>
	);
};
