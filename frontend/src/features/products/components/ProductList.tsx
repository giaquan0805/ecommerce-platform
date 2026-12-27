import { useProducts } from "../hooks/useProducts";
import { ProductCard } from "./ProductCard";
import type { ProductQueryParameters } from "../api/productApi";

import "../../../styles/catalog.css";

type ProductListProps = {
	title?: string;
	params?: ProductQueryParameters;
	onPageChange?: (page: number) => void;
};

export const ProductList = ({
	title = "Sản phẩm",
	params = { Page: 1, PageSize: 12 },
	onPageChange,
}: ProductListProps) => {
	const { data, isPending, isError } = useProducts(params);

	if (isPending) {
		return <p>Đang tải sản phẩm...</p>;
	}

	if (isError) {
		return <p>Không thể tải danh sách sản phẩm.</p>;
	}

	const products = data?.items ?? [];
	const page = Number(data?.page ?? 1);
	const totalPages = Number(data?.totalPages ?? 0);

	return (
		<section className="product-section">
			<div className="product-list-header">
				<h3 className="section-title mb-0">{title}</h3>

				{onPageChange && (
					<span className="product-list-count">
						{data?.totalCount ?? 0} sản phẩm
					</span>
				)}
			</div>

			{products.length === 0 && (
				<div className="product-list-empty">
					<i className="bi bi-search" />

					<h6 className="mt-3">Không tìm thấy sản phẩm</h6>

					<p className="text-muted mb-0">
						Vui lòng thử từ khóa hoặc danh mục khác.
					</p>
				</div>
			)}

			<div className="product-grid">
				{products.map((product) => (
					<ProductCard key={product.id} product={product} />
				))}
			</div>

			{onPageChange && totalPages > 1 && (
				<div className="product-pagination">
					<button
						className="btn fashion-btn-outline"
						disabled={page <= 1}
						onClick={() => onPageChange(page - 1)}
					>
						Trước
					</button>

					<span>
						{page} / {totalPages}
					</span>

					<button
						className="btn fashion-btn-outline"
						disabled={page >= totalPages}
						onClick={() => onPageChange(page + 1)}
					>
						Sau
					</button>
				</div>
			)}
		</section>
	);
};
