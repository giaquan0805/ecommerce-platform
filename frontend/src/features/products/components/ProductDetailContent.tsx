import { useState } from "react";
import { Row, Col } from "react-bootstrap";
import { FaStar } from "react-icons/fa";

import type { ProductDetailResponse } from "../api/productApi";
import { formatCurrency } from "../../../shared/utils/formatCurrency";
import { AddToCartButton } from "../../cart/components/AddToCartButton";
import { TryOnButton } from "../../try-on/components/TryOnButton";
import { MixMatchSection } from "../../mix-match/components/MixMatchSection";
import { BsShop } from "react-icons/bs";
import { getColorHex } from "../../../shared/utils/getColorHex";
import { Link } from "react-router";

type ProductDetailContentProps = {
	product: ProductDetailResponse;
};

export const ProductDetailContent = ({
	product,
}: ProductDetailContentProps) => {
	const variants = product.variants ?? [];
	const images = product.images ?? [];

	const [selectedColor, setSelectedColor] = useState(variants[0]?.color ?? "");

	const [selectedSize, setSelectedSize] = useState(variants[0]?.size ?? "");

	const [selectedImage, setSelectedImage] = useState("");

	const colors = [
		...new Set(variants.map((variant) => variant.color ?? "")),
	].filter(Boolean);

	const availableVariants = variants.filter(
		(variant) => variant.color === selectedColor,
	);

	const sizes = [
		...new Set(availableVariants.map((variant) => variant.size ?? "")),
	].filter(Boolean);

	const selectedVariant = availableVariants.find(
		(variant) => variant.size === selectedSize,
	);

	const colorImages = images.filter(
		(image) =>
			!image.color || image.color.toLowerCase() === selectedColor.toLowerCase(),
	);

	const displayImages = colorImages.length > 0 ? colorImages : images;

	const mainImage =
		selectedImage ||
		displayImages.find((image) => image.isPrimary)?.imageUrl ||
		displayImages[0]?.imageUrl;

	const handleColorChange = (color: string) => {
		setSelectedColor(color);

		const firstVariant = variants.find((variant) => variant.color === color);

		setSelectedSize(firstVariant?.size ?? "");
		setSelectedImage("");
	};

	return (
		<div className="product-detail">
			<Row className="g-4">
				{/* Product Images */}

				<Col md={5}>
					{mainImage ? (
						<img
							src={mainImage}
							alt={product.name}
							className="product-detail__main-image"
						/>
					) : (
						<div className="product-detail__main-image d-flex align-items-center justify-content-center">
							Chưa có hình ảnh
						</div>
					)}

					<div className="product-detail__thumbnails">
						{displayImages.map((image) => (
							<button
								key={image.id}
								type="button"
								className={`product-detail__thumbnail ${
									mainImage === image.imageUrl ? "selected" : ""
								}`}
								onClick={() => setSelectedImage(image.imageUrl ?? "")}
							>
								<img
									src={image.imageUrl ?? ""}
									alt={image.altText ?? product.name}
								/>
							</button>
						))}
					</div>
				</Col>

				{/* Product Information */}

				<Col md={7}>
					<h1 className="product-detail__name">{product.name}</h1>

					<div className="product-detail__rating">
						<FaStar color="#ffb400" />

						{Number(product.averageRating ?? 0).toFixed(1)}

						<span>({product.reviewCount ?? 0} đánh giá)</span>
					</div>

					<div className="product-detail__price">
						{formatCurrency(selectedVariant?.price ?? product.minPrice ?? 0)}
					</div>

					<div className="product-detail__option">
						<span>Màu sắc</span>

						<div>
							<div className="product-detail__option-list">
								{colors.map((color) => {
									const hex = getColorHex(color);

									return (
										<button
											key={color}
											type="button"
											title={color}
											aria-label={`Chọn màu ${color}`}
											aria-pressed={selectedColor === color}
											className={`product-color-swatch ${
												selectedColor === color ? "selected" : ""
											}`}
											onClick={() => handleColorChange(color)}
										>
											{hex ? (
												<span
													className="product-color-swatch__color"
													style={{ backgroundColor: hex }}
												/>
											) : (
												<span>{color}</span>
											)}
										</button>
									);
								})}
							</div>

							<small className="product-color-name">{selectedColor}</small>
						</div>
					</div>

					<div className="product-detail__option">
						<span>Kích thước</span>

						<div className="product-detail__option-list">
							{sizes.map((size) => (
								<button
									key={size}
									className={`variant-button ${
										selectedSize === size ? "selected" : ""
									}`}
									onClick={() => setSelectedSize(size)}
								>
									{size}
								</button>
							))}
						</div>
					</div>

					<div className="product-detail__actions">
						<AddToCartButton
							key={selectedVariant?.id}
							variantId={selectedVariant?.id}
							stockQuantity={Number(selectedVariant?.stockQuantity ?? 0)}
							secondaryAction={
								product.isTryOnEnabled && product.id && selectedColor ? (
									<TryOnButton
										key={`${product.id}-${selectedColor}`}
										productId={product.id}
										productName={product.name ?? ""}
										selectedColor={selectedColor}
										garmentImage={mainImage}
									/>
								) : null
							}
						/>
					</div>
				</Col>
			</Row>

			<div className="product-detail__shop">
				<div className="product-detail__shop-icon">
					<BsShop size={26} />
				</div>

				<div>
					<div className="fw-semibold">{product.shopName}</div>

					<small className="text-muted">Cửa hàng thời trang</small>
				</div>

				{product.shopId != null && (
					<Link to={`/shops/${product.shopId}`} className="product-view-shop">
						Xem cửa hàng
					</Link>
				)}
			</div>

			<hr />

			<section className="product-description">
				<h4>Chi tiết sản phẩm</h4>

				<div className="product-specifications">
					<div className="product-specifications__row">
						<span>Danh mục</span>
						<strong>{product.categoryName}</strong>
					</div>

					<div className="product-specifications__row">
						<span>Chất liệu</span>
						<strong>{product.material || "Chưa cập nhật"}</strong>
					</div>

					<div className="product-specifications__row">
						<span>Giới tính</span>
						<strong>{product.gender || "Chưa cập nhật"}</strong>
					</div>
				</div>

				<h4>Mô tả sản phẩm</h4>

				<p style={{ whiteSpace: "pre-wrap" }}>
					{product.description || "Chưa có mô tả."}
				</p>
			</section>

			{product.id &&
				selectedVariant?.id &&
				Number(selectedVariant.stockQuantity ?? 0) > 0 && (
					<MixMatchSection
						key={`${product.id}-${selectedVariant.id}`}
						productId={product.id}
						variantId={selectedVariant.id}
						productName={product.name ?? ""}
						productImage={mainImage}
						sourcePrice={Number(selectedVariant.price ?? 0)}
						sourceColor={selectedColor}
						sourceSize={selectedSize}
					/>
				)}
		</div>
	);
};
