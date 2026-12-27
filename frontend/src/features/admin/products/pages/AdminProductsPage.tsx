import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { adminProductApi } from "../api/adminProductApi";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";

const productStatuses: Record<string, string> = {
	Draft: "Bản nháp",
	Active: "Đang bán",
	Hidden: "Ngừng bán",
	Archived: "Đã lưu trữ",
};

export const AdminProductsPage = () => {
	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [search, setSearch] = useState("");
	const [status, setStatus] = useState("");
	const [blocked, setBlocked] = useState("");

	const [selectedId, setSelectedId] = useState<string | null>(null);

	const [showBlockForm, setShowBlockForm] = useState(false);
	const [reason, setReason] = useState("");

	const productsQuery = useQuery({
		queryKey: ["admin-products", page, search, status, blocked],

		queryFn: () =>
			adminProductApi.getProducts({
				Page: page,
				PageSize: 10,
				Search: search.trim() || undefined,
				Status: status === "" ? undefined : Number(status),
				IsBlockedByAdmin: blocked === "" ? undefined : blocked === "true",
			}),
	});

	const detailQuery = useQuery({
		queryKey: ["admin-product-detail", selectedId],
		queryFn: () => adminProductApi.getProductById(selectedId!),
		enabled: selectedId !== null,
	});

	const moderationMutation = useMutation({
		mutationFn: async ({
			id,
			isBlocked,
		}: {
			id: string;
			isBlocked: boolean;
		}) => {
			if (isBlocked) {
				await adminProductApi.unblockProduct(id);
			} else {
				await adminProductApi.blockProduct(id, reason.trim());
			}
		},

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["admin-products"],
			});

			queryClient.invalidateQueries({
				queryKey: ["admin-product-detail"],
			});

			queryClient.invalidateQueries({
				queryKey: ["admin-dashboard"],
			});

			setPage(1);
			closeModal();
		},
	});

	const closeModal = () => {
		setSelectedId(null);
		setShowBlockForm(false);
		setReason("");
		moderationMutation.reset();
	};

	const data = productsQuery.data;
	const product = detailQuery.data;

	const error = moderationMutation.error;

	const errorMessage = isAxiosError(error)
		? error.response?.data?.detail ||
			error.response?.data?.message ||
			"Thao tác thất bại."
		: "Thao tác thất bại.";

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Kiểm duyệt sản phẩm</h3>

			<div className="card card-outline card-primary">
				<div className="card-header">
					<div className="row g-2">
						<div className="col-md-5">
							<input
								className="form-control"
								placeholder="Tìm sản phẩm, cửa hàng..."
								value={search}
								maxLength={200}
								onChange={(e) => {
									setSearch(e.target.value);
									setPage(1);
								}}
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
								<option value="">Trạng thái sản phẩm</option>
								<option value="0">Bản nháp</option>
								<option value="1">Đang bán</option>
								<option value="2">Ngừng bán</option>
								<option value="3">Đã lưu trữ</option>
							</select>
						</div>

						<div className="col-md-4">
							<select
								className="form-select"
								value={blocked}
								onChange={(e) => {
									setBlocked(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả trạng thái kiểm duyệt</option>
								<option value="false">Không bị chặn</option>
								<option value="true">Đã bị chặn</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{productsQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : productsQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải danh sách sản phẩm.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>Sản phẩm</th>
									<th>Cửa hàng</th>
									<th>Danh mục</th>
									<th>Giá</th>
									<th>Tồn kho</th>
									<th>Trạng thái</th>
									<th>Kiểm duyệt</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((item) => (
									<tr key={item.id}>
										<td>
											<div className="d-flex align-items-center gap-2">
												{item.primaryImageUrl && (
													<img
														src={item.primaryImageUrl}
														alt={item.name}
														width={60}
														height={60}
														className="rounded object-fit-cover"
													/>
												)}

												<div>
													<strong>{item.name}</strong>
													<div className="text-muted small">#{item.id}</div>
												</div>
											</div>
										</td>

										<td>{item.shopName}</td>
										<td>{item.categoryName}</td>

										<td>
											{item.minPrice != null
												? formatCurrency(item.minPrice)
												: "—"}
										</td>

										<td>{item.totalStockQuantity}</td>

										<td>
											<span className="badge text-bg-secondary">
												{productStatuses[item.status ?? ""]}
											</span>
										</td>

										<td>
											<span
												className={`badge ${
													item.isBlockedByAdmin
														? "text-bg-danger"
														: "text-bg-success"
												}`}
											>
												{item.isBlockedByAdmin ? "Đã chặn" : "Không bị chặn"}
											</span>
										</td>

										<td>
											<button
												className="btn btn-sm btn-outline-primary"
												onClick={() => setSelectedId(String(item.id))}
											>
												Chi tiết
											</button>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={8} className="text-center py-4">
											Không tìm thấy sản phẩm.
										</td>
									</tr>
								)}
							</tbody>
						</table>
					)}
				</div>

				<div className="card-footer d-flex justify-content-end align-items-center gap-2">
					<button
						className="btn btn-sm btn-outline-secondary"
						disabled={!data?.hasPreviousPage}
						onClick={() => setPage((p) => p - 1)}
					>
						Trước
					</button>

					<span>
						Trang {page}/{Math.max(1, Number(data?.totalPages ?? 0))}
					</span>

					<button
						className="btn btn-sm btn-outline-secondary"
						disabled={!data?.hasNextPage}
						onClick={() => setPage((p) => p + 1)}
					>
						Sau
					</button>
				</div>
			</div>

			{/* Modal chi tiết sản phẩm */}
			<Modal
				show={selectedId !== null}
				onHide={() => {
					if (!moderationMutation.isPending) closeModal();
				}}
				size="xl"
				centered
			>
				<Modal.Header closeButton={!moderationMutation.isPending}>
					<Modal.Title>Chi tiết sản phẩm</Modal.Title>
				</Modal.Header>

				<Modal.Body>
					{detailQuery.isPending ? (
						<p>Đang tải...</p>
					) : detailQuery.isError ? (
						<p className="text-danger">Không thể tải chi tiết sản phẩm.</p>
					) : (
						product && (
							<>
								<div className="row mb-4">
									<div className="col-md-4">
										{product.primaryImageUrl && (
											<img
												src={product.primaryImageUrl}
												alt={product.name}
												className="w-100 rounded"
												style={{
													maxHeight: 350,
													objectFit: "contain",
												}}
											/>
										)}
									</div>

									<div className="col-md-8">
										<h4>{product.name}</h4>

										<p>Cửa hàng: {product.shopName}</p>
										<p>Chủ sở hữu: {product.ownerFullName}</p>
										<p>Email: {product.ownerEmail}</p>
										<p>Danh mục: {product.categoryName}</p>
										<p>Chất liệu: {product.material || "—"}</p>
										<p>Giới tính: {product.gender || "—"}</p>
										<p>Trạng thái: {productStatuses[product.status ?? ""]}</p>

										<p>
											AI Try-On:{" "}
											<span
												className={`badge ${
													product.isTryOnEnabled
														? "text-bg-success"
														: "text-bg-secondary"
												}`}
											>
												{product.isTryOnEnabled ? "Đang bật" : "Đang tắt"}
											</span>
										</p>

										{product.isBlockedByAdmin && (
											<div className="alert alert-danger">
												<strong>Sản phẩm đang bị chặn.</strong>
												<div>Lý do: {product.blockReason}</div>
											</div>
										)}
									</div>
								</div>

								<h5>Mô tả sản phẩm</h5>

								<p style={{ whiteSpace: "pre-wrap" }}>
									{product.description || "Chưa có mô tả."}
								</p>

								<hr />

								<h5>Danh sách biến thể</h5>

								<div className="table-responsive">
									<table className="table table-bordered">
										<thead>
											<tr>
												<th>SKU</th>
												<th>Màu sắc</th>
												<th>Kích thước</th>
												<th>Giá</th>
												<th>Tồn kho</th>
												<th>Trạng thái</th>
											</tr>
										</thead>

										<tbody>
											{product.variants?.map((variant) => (
												<tr key={variant.id}>
													<td>{variant.sku}</td>
													<td>{variant.color}</td>
													<td>{variant.size}</td>
													<td>{formatCurrency(variant.price ?? 0)}</td>
													<td>{variant.stockQuantity}</td>
													<td>{variant.status}</td>
												</tr>
											))}
										</tbody>
									</table>
								</div>

								<h5 className="mt-3">Hình ảnh sản phẩm</h5>

								<div className="d-flex flex-wrap gap-3">
									{product.images?.map((image) => (
										<div key={image.id} className="text-center">
											<img
												src={image.imageUrl}
												alt={image.altText ?? product.name}
												width={110}
												height={120}
												className="rounded border object-fit-cover"
											/>

											<div className="small mt-1">{image.imageType}</div>

											<small className="text-muted">{image.color || "—"}</small>
										</div>
									))}
								</div>

								{showBlockForm && (
									<div className="alert alert-warning mt-4">
										<label className="form-label fw-semibold">
											Lý do chặn sản phẩm *
										</label>

										<textarea
											className="form-control"
											rows={3}
											maxLength={500}
											value={reason}
											disabled={moderationMutation.isPending}
											onChange={(e) => setReason(e.target.value)}
											placeholder="Nhập lý do vi phạm..."
										/>
									</div>
								)}

								{moderationMutation.isError && (
									<div className="alert alert-danger mt-3">
										{typeof errorMessage === "string"
											? errorMessage
											: "Thao tác thất bại."}
									</div>
								)}
							</>
						)
					)}
				</Modal.Body>

				<Modal.Footer>
					{product && !detailQuery.isError && product.status !== "Archived" && (
						<>
							{product.isBlockedByAdmin ? (
								<Button
									variant="success"
									disabled={moderationMutation.isPending}
									onClick={() => {
										if (selectedId && window.confirm("Bỏ chặn sản phẩm này?")) {
											moderationMutation.mutate({
												id: selectedId,
												isBlocked: true,
											});
										}
									}}
								>
									Bỏ chặn sản phẩm
								</Button>
							) : showBlockForm ? (
								<Button
									variant="danger"
									disabled={!reason.trim() || moderationMutation.isPending}
									onClick={() => {
										if (selectedId) {
											moderationMutation.mutate({
												id: selectedId,
												isBlocked: false,
											});
										}
									}}
								>
									Xác nhận chặn
								</Button>
							) : (
								<Button variant="danger" onClick={() => setShowBlockForm(true)}>
									Chặn sản phẩm
								</Button>
							)}
						</>
					)}

					<Button
						variant="secondary"
						disabled={moderationMutation.isPending}
						onClick={closeModal}
					>
						Đóng
					</Button>
				</Modal.Footer>
			</Modal>
		</div>
	);
};
