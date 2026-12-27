import { useState, type FormEvent } from "react";
import { Link } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { useSellerShop } from "../../context/SellerShopContext";
import { sellerProductApi } from "../api/sellerProductApi";
import { getProductStatus } from "../utils/productStatus";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";

export const SellerProductsPage = () => {
	const { shopId, selectedShop, isLoading } = useSellerShop();

	const [page, setPage] = useState(1);
	const [keyword, setKeyword] = useState("");
	const [search, setSearch] = useState("");
	const [status, setStatus] = useState("");

	const { data, isPending, isError } = useQuery({
		queryKey: ["seller-products", shopId, page, search, status],
		queryFn: () =>
			sellerProductApi.getProducts(shopId!, {
				Page: page,
				PageSize: 10,
				Search: search || undefined,
				Status: status === "" ? undefined : Number(status),
			}),
		enabled: Boolean(shopId),
	});

	const products = data?.items ?? [];
	const shopQuery = `?shopId=${shopId}`;

	const handleSearch = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();
		setPage(1);
		setSearch(keyword.trim());
	};

	if (isLoading) {
		return <div className="p-3">Đang tải cửa hàng...</div>;
	}

	if (!shopId) {
		return (
			<div className="alert alert-warning m-3">
				Bạn chưa có cửa hàng để quản lý.
			</div>
		);
	}

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid">
					<div className="d-flex justify-content-between align-items-center">
						<h1 className="mb-0 fs-3">Quản lý sản phẩm</h1>

						{selectedShop?.status === "Active" && (
							<Link
								to={`/seller/products/new${shopQuery}`}
								className="btn btn-primary"
							>
								<i className="bi bi-plus-lg me-2"></i>
								Thêm sản phẩm
							</Link>
						)}
					</div>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					<div className="card">
						<div className="card-header">
							<form
								className="row g-2 align-items-center"
								onSubmit={handleSearch}
							>
								<div className="col-md-5">
									<input
										className="form-control"
										placeholder="Tìm kiếm sản phẩm..."
										value={keyword}
										onChange={(e) => setKeyword(e.target.value)}
									/>
								</div>

								<div className="col-md-3">
									<select
										className="form-select"
										value={status}
										onChange={(e) => {
											setStatus(e.target.value);
											setPage(1);
										}}
									>
										<option value="">Tất cả trạng thái</option>
										<option value="0">Bản nháp</option>
										<option value="1">Đang bán</option>
										<option value="2">Ngừng bán</option>
										<option value="3">Đã lưu trữ</option>
									</select>
								</div>

								<div className="col-auto">
									<button className="btn btn-primary" type="submit">
										<i className="bi bi-search me-2"></i>
										Tìm kiếm
									</button>
								</div>
							</form>
						</div>

						<div className="card-body table-responsive p-0">
							{isPending ? (
								<div className="p-3">Đang tải sản phẩm...</div>
							) : isError ? (
								<div className="p-3 text-danger">
									Không thể tải danh sách sản phẩm.
								</div>
							) : products.length === 0 ? (
								<div className="p-3">Không có sản phẩm.</div>
							) : (
								<table className="table table-hover align-middle mb-0">
									<thead>
										<tr>
											<th>Hình ảnh</th>
											<th>Tên sản phẩm</th>
											<th>Danh mục</th>
											<th>Giá bán</th>
											<th>Tồn kho</th>
											<th>Trạng thái</th>
											<th>AI Try-On</th>
											<th>Thao tác</th>
										</tr>
									</thead>

									<tbody>
										{products.map((product) => {
											const productStatus = getProductStatus(product.status);

											return (
												<tr key={product.id}>
													<td>
														{product.primaryImageUrl ? (
															<img
																src={product.primaryImageUrl}
																alt={product.name}
																className="rounded"
																style={{
																	width: 65,
																	height: 65,
																	objectFit: "cover",
																}}
															/>
														) : (
															<i className="bi bi-image fs-2 text-secondary"></i>
														)}
													</td>

													<td>
														<strong>{product.name}</strong>
														<div className="small text-secondary">
															{product.variantCount ?? 0} biến thể
														</div>
													</td>

													<td>{product.categoryName}</td>

													<td>
														{product.minPrice == null
															? "Chưa có giá"
															: formatCurrency(product.minPrice)}

														{product.minPrice != null &&
															product.maxPrice != null &&
															Number(product.maxPrice) >
																Number(product.minPrice) && (
																<>
																	{" - "}
																	{formatCurrency(product.maxPrice)}
																</>
															)}
													</td>

													<td>{product.totalStockQuantity ?? 0}</td>

													<td>
														<span
															className={`badge text-bg-${productStatus.color}`}
														>
															{productStatus.label}
														</span>

														{product.isBlockedByAdmin && (
															<div className="mt-1">
																<span className="badge text-bg-danger">
																	Bị khóa bởi Admin
																</span>
															</div>
														)}
													</td>

													<td>
														<span
															className={`badge text-bg-${
																product.isTryOnEnabled ? "success" : "secondary"
															}`}
														>
															{product.isTryOnEnabled ? "Đã bật" : "Đã tắt"}
														</span>
													</td>

													<td>
														<Link
															to={`/seller/products/${product.id}${shopQuery}`}
															className="btn btn-sm btn-primary"
														>
															<i className="bi bi-pencil-square me-1"></i>
															Quản lý
														</Link>
													</td>
												</tr>
											);
										})}
									</tbody>
								</table>
							)}
						</div>

						<div className="card-footer d-flex justify-content-between align-items-center">
							<span>Tổng cộng: {data?.totalCount ?? 0} sản phẩm</span>

							<div className="d-flex align-items-center gap-2">
								<button
									className="btn btn-sm btn-outline-secondary"
									disabled={!data?.hasPreviousPage || isPending}
									onClick={() => setPage((prev) => prev - 1)}
								>
									Trước
								</button>

								<span>
									Trang {page}/{Math.max(1, Number(data?.totalPages ?? 0))}
								</span>

								<button
									className="btn btn-sm btn-outline-secondary"
									disabled={!data?.hasNextPage || isPending}
									onClick={() => setPage((prev) => prev + 1)}
								>
									Sau
								</button>
							</div>
						</div>
					</div>
				</div>
			</div>
		</>
	);
};
