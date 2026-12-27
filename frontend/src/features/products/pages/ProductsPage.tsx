import { Container } from "react-bootstrap";
import { Link, useSearchParams } from "react-router";

import { ProductList } from "../components/ProductList";
import { useCategories } from "../../categories/hooks/useCategories";

export const ProductsPage = () => {
	const [searchParams, setSearchParams] = useSearchParams();

	const { data: categories = [] } = useCategories();

	const search = searchParams.get("search") ?? "";
	const categoryId = searchParams.get("categoryId");
	const requestedPage = Number(searchParams.get("page") ?? 1);

	const page =
		Number.isInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1;

	const selectedCategory = categories.find(
		(category) => String(category.id) === categoryId,
	);

	const title = search
		? `Kết quả tìm kiếm: "${search}"`
		: (selectedCategory?.name ?? "Tất cả sản phẩm");

	const handlePageChange = (newPage: number) => {
		const params = new URLSearchParams(searchParams);

		params.set("page", String(newPage));
		setSearchParams(params);
	};

	return (
		<Container className="catalog-page py-4">
			<div className="catalog-breadcrumb">
				<Link to="/">Trang chủ</Link>

				<i className="bi bi-chevron-right" />

				<span>{selectedCategory?.name ?? "Sản phẩm"}</span>
			</div>

			<ProductList
				title={title}
				params={{
					Search: search || undefined,
					CategoryId: categoryId || undefined,
					Page: page,
					PageSize: 12,
				}}
				onPageChange={handlePageChange}
			/>
		</Container>
	);
};
