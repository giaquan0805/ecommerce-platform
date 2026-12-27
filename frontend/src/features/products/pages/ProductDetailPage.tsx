import { Link, useParams } from "react-router";
import { Container } from "react-bootstrap";

import { useProductDetail } from "../hooks/useProductDetail";
import { ProductDetailContent } from "../components/ProductDetailContent";

import "../../../styles/product-detail.css";
import { ProductReviewsSection } from "../../reviews/components/ProductReviewsSection";

export const ProductDetailPage = () => {
	const { id } = useParams();

	const { data: product, isPending, isError } = useProductDetail(id ?? "");

	if (isPending) {
		return <Container className="py-4">Đang tải sản phẩm...</Container>;
	}

	if (isError || !product) {
		return <Container className="py-4">Không tìm thấy sản phẩm.</Container>;
	}

	return (
		<Container className="py-4">
			<nav className="product-breadcrumb" aria-label="Đường dẫn điều hướng">
				<Link to="/">Trang chủ</Link>

				<span>›</span>

				<Link to="/products">Khám phá thời trang</Link>

				<span>›</span>

				<span className="product-breadcrumb__current">{product.name}</span>
			</nav>
			<ProductDetailContent key={id} product={product} />
			<ProductReviewsSection
				key={product.id}
				productId={product.id!}
				averageRating={product.averageRating}
				reviewCount={product.reviewCount}
			/>
		</Container>
	);
};
