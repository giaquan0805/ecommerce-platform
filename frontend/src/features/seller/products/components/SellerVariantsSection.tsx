import { useState, type FormEvent } from "react";
import { isAxiosError } from "axios";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	sellerVariantApi,
	type SellerProductVariantResponse,
} from "../api/sellerVariantApi";
import { getApiError } from "../../../../shared/utils/getApiError";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";

interface SellerVariantsSectionProps {
	shopId: string;
	productId: string;
	canEdit: boolean;
}

type FormMode = "create" | "price" | "stock" | null;

export const SellerVariantsSection = ({
	shopId,
	productId,
	canEdit,
}: SellerVariantsSectionProps) => {
	const queryClient = useQueryClient();

	const queryKey = ["seller-product-variants", shopId, productId];

	const {
		data: variants = [],
		isPending,
		isError,
	} = useQuery({
		queryKey,
		queryFn: () => sellerVariantApi.getVariants(shopId, productId),
	});

	const [mode, setMode] = useState<FormMode>(null);

	const [selectedVariant, setSelectedVariant] =
		useState<SellerProductVariantResponse | null>(null);

	const [sku, setSku] = useState("");
	const [size, setSize] = useState("");
	const [color, setColor] = useState("");
	const [price, setPrice] = useState("");
	const [stock, setStock] = useState("0");

	const [error, setError] = useState("");
	const [message, setMessage] = useState("");

	const resetForm = () => {
		setMode(null);
		setSelectedVariant(null);
		setSku("");
		setSize("");
		setColor("");
		setPrice("");
		setStock("0");
	};

	const refreshData = async () => {
		await Promise.all([
			queryClient.invalidateQueries({ queryKey }),

			queryClient.invalidateQueries({
				queryKey: ["seller-product", shopId, productId],
			}),

			queryClient.invalidateQueries({
				queryKey: ["seller-products", shopId],
			}),
		]);
	};

	const mutation = useMutation({
		mutationFn: (action: () => Promise<unknown>) => action(),

		onSuccess: async () => {
			await refreshData();

			resetForm();
			setError("");
			setMessage("Thao tác thành công.");
		},

		onError: async (error) => {
			setMessage("");

			setError(getApiError(error));

			if (
				mode === "stock" &&
				isAxiosError(error) &&
				error.response?.status === 409
			) {
				resetForm();
				await refreshData();

				setError("Tồn kho đã thay đổi. Vui lòng mở lại và cập nhật.");
			}
		},
	});

	const handleCreate = () => {
		resetForm();
		setError("");
		setMessage("");
		setMode("create");
	};

	const handleEdit = (
		variant: SellerProductVariantResponse,
		editMode: "price" | "stock",
	) => {
		setSelectedVariant(variant);
		setPrice(String(variant.price ?? ""));
		setStock(String(variant.stockQuantity ?? 0));
		setError("");
		setMessage("");
		setMode(editMode);
	};

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		setError("");
		setMessage("");

		if (mode === "create") {
			if (!sku.trim() || !size.trim() || !color.trim()) {
				setError("Vui lòng nhập đầy đủ SKU, kích thước và màu sắc.");
				return;
			}

			mutation.mutate(() =>
				sellerVariantApi.createVariant(shopId, productId, {
					sku: sku.trim(),
					size: size.trim(),
					color: color.trim(),
					price: Number(price),
					stockQuantity: Number(stock),
				}),
			);

			return;
		}

		if (!selectedVariant?.id) {
			return;
		}

		const id = String(selectedVariant.id);

		if (mode === "price") {
			mutation.mutate(() =>
				sellerVariantApi.updatePrice(shopId, productId, id, {
					price: Number(price),
				}),
			);
		}

		if (mode === "stock") {
			mutation.mutate(() =>
				sellerVariantApi.updateStock(shopId, productId, id, {
					stockQuantity: Number(stock),
					expectedStockQuantity: Number(selectedVariant.stockQuantity ?? 0),
				}),
			);
		}
	};

	const handleToggleStatus = (variant: SellerProductVariantResponse) => {
		const id = String(variant.id);

		setError("");
		setMessage("");

		mutation.mutate(() =>
			variant.status === "Active"
				? sellerVariantApi.deactivateVariant(shopId, productId, id)
				: sellerVariantApi.activateVariant(shopId, productId, id),
		);
	};

	const isBusy = mutation.isPending;

	return (
		<div className="card card-primary card-outline mt-3">
			<div className="card-header d-flex align-items-center">
				<h3 className="card-title">Biến thể sản phẩm ({variants.length})</h3>

				<button
					className="btn btn-sm btn-primary ms-auto"
					disabled={!canEdit || isBusy}
					onClick={handleCreate}
				>
					<i className="bi bi-plus-lg me-2"></i>
					Thêm biến thể
				</button>
			</div>

			<div className="card-body">
				{error && <div className="alert alert-danger">{error}</div>}

				{message && <div className="alert alert-success">{message}</div>}

				{mode && (
					<form
						className="border rounded p-3 mb-3 bg-body-tertiary"
						onSubmit={handleSubmit}
					>
						<h5 className="mb-3">
							{mode === "create"
								? "Thêm biến thể mới"
								: mode === "price"
									? `Cập nhật giá - ${selectedVariant?.sku}`
									: `Cập nhật tồn kho - ${selectedVariant?.sku}`}
						</h5>

						<fieldset disabled={isBusy || !canEdit}>
							<div className="row g-3">
								{mode === "create" && (
									<>
										<div className="col-md-4">
											<label className="form-label">SKU *</label>

											<input
												className="form-control"
												required
												maxLength={100}
												placeholder="VD: AT001-BLACK-M"
												value={sku}
												onChange={(e) => setSku(e.target.value)}
											/>
										</div>

										<div className="col-md-4">
											<label className="form-label">Màu sắc *</label>

											<input
												className="form-control"
												required
												maxLength={50}
												placeholder="VD: Black"
												value={color}
												onChange={(e) => setColor(e.target.value)}
											/>
										</div>

										<div className="col-md-4">
											<label className="form-label">Kích thước *</label>

											<input
												className="form-control"
												required
												maxLength={30}
												placeholder="VD: M"
												value={size}
												onChange={(e) => setSize(e.target.value)}
											/>
										</div>
									</>
								)}

								{(mode === "create" || mode === "price") && (
									<div className="col-md-6">
										<label className="form-label">Giá bán (VNĐ) *</label>

										<input
											type="number"
											className="form-control"
											required
											min={0.01}
											step={0.01}
											value={price}
											onChange={(e) => setPrice(e.target.value)}
										/>
									</div>
								)}

								{(mode === "create" || mode === "stock") && (
									<div className="col-md-6">
										<label className="form-label">Số lượng tồn kho *</label>

										<input
											type="number"
											className="form-control"
											required
											min={0}
											max={2147483647}
											step={1}
											value={stock}
											onChange={(e) => setStock(e.target.value)}
										/>
									</div>
								)}
							</div>
						</fieldset>

						<div className="d-flex gap-2 mt-3">
							<button
								type="submit"
								className="btn btn-primary"
								disabled={isBusy || !canEdit}
							>
								{isBusy ? "Đang lưu..." : "Lưu"}
							</button>

							<button
								type="button"
								className="btn btn-secondary"
								disabled={isBusy}
								onClick={resetForm}
							>
								Hủy
							</button>
						</div>
					</form>
				)}

				{isPending ? (
					<div>Đang tải biến thể...</div>
				) : isError ? (
					<div className="text-danger">Không thể tải danh sách biến thể.</div>
				) : variants.length === 0 ? (
					<div className="text-secondary">Sản phẩm chưa có biến thể.</div>
				) : (
					<div className="table-responsive">
						<table className="table table-bordered table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>SKU</th>
									<th>Màu sắc</th>
									<th>Kích thước</th>
									<th>Giá bán</th>
									<th>Tồn kho</th>
									<th>Trạng thái</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{variants.map((variant) => (
									<tr key={variant.id}>
										<td>{variant.sku}</td>
										<td>{variant.color}</td>
										<td>{variant.size}</td>
										<td>{formatCurrency(variant.price ?? 0)}</td>
										<td>{variant.stockQuantity}</td>

										<td>
											<span
												className={`badge text-bg-${
													variant.status === "Active" ? "success" : "secondary"
												}`}
											>
												{variant.status === "Active"
													? "Hoạt động"
													: "Đã vô hiệu hóa"}
											</span>
										</td>

										<td>
											<div className="d-flex gap-1 flex-wrap">
												<button
													className="btn btn-sm btn-outline-primary"
													disabled={!canEdit || isBusy}
													onClick={() => handleEdit(variant, "price")}
												>
													Sửa giá
												</button>

												<button
													className="btn btn-sm btn-outline-primary"
													disabled={!canEdit || isBusy}
													onClick={() => handleEdit(variant, "stock")}
												>
													Tồn kho
												</button>

												<button
													className={`btn btn-sm ${
														variant.status === "Active"
															? "btn-outline-danger"
															: "btn-outline-success"
													}`}
													disabled={!canEdit || isBusy || mode !== null}
													onClick={() => handleToggleStatus(variant)}
												>
													{variant.status === "Active"
														? "Vô hiệu hóa"
														: "Kích hoạt"}
												</button>
											</div>
										</td>
									</tr>
								))}
							</tbody>
						</table>
					</div>
				)}
			</div>
		</div>
	);
};
