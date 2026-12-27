import { useState, type FormEvent } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	sellerImageApi,
	type SellerProductImageResponse,
} from "../api/sellerImageApi";
import { sellerVariantApi } from "../api/sellerVariantApi";
import { getApiError } from "../../../../shared/utils/getApiError";

interface SellerImagesSectionProps {
	shopId: string;
	productId: string;
	canEdit: boolean;
}

type FormMode = "upload" | "edit" | null;

export const SellerImagesSection = ({
	shopId,
	productId,
	canEdit,
}: SellerImagesSectionProps) => {
	const queryClient = useQueryClient();

	const queryKey = ["seller-product-images", shopId, productId];

	const {
		data: images = [],
		isPending,
		isError,
	} = useQuery({
		queryKey,
		queryFn: () => sellerImageApi.getImages(shopId, productId),
	});

	const { data: variants = [] } = useQuery({
		queryKey: ["seller-product-variants", shopId, productId],
		queryFn: () => sellerVariantApi.getVariants(shopId, productId),
	});

	const colors = [
		...new Set(
			variants
				.map((variant) => variant.color)
				.filter((color): color is string => Boolean(color)),
		),
	];

	const [mode, setMode] = useState<FormMode>(null);
	const [editingId, setEditingId] = useState<string | null>(null);

	const [file, setFile] = useState<File | null>(null);
	const [imageType, setImageType] = useState(0);
	const [color, setColor] = useState("");
	const [isPrimary, setIsPrimary] = useState(false);
	const [sortOrder, setSortOrder] = useState("0");
	const [altText, setAltText] = useState("");

	const [error, setError] = useState("");
	const [message, setMessage] = useState("");

	const resetForm = () => {
		setMode(null);
		setEditingId(null);
		setFile(null);
		setImageType(0);
		setColor("");
		setIsPrimary(false);
		setSortOrder("0");
		setAltText("");
	};

	const mutation = useMutation({
		mutationFn: (action: () => Promise<unknown>) => action(),

		onSuccess: async () => {
			await Promise.all([
				queryClient.invalidateQueries({ queryKey }),

				queryClient.invalidateQueries({
					queryKey: ["seller-product", shopId, productId],
				}),

				queryClient.invalidateQueries({
					queryKey: ["seller-products", shopId],
				}),
			]);

			resetForm();
			setError("");
			setMessage("Thao tác thành công.");
		},

		onError: (error) => {
			setMessage("");
			setError(getApiError(error));
		},
	});

	const isBusy = mutation.isPending;

	const handleUpload = () => {
		resetForm();
		setError("");
		setMessage("");
		setMode("upload");
	};

	const handleEdit = (image: SellerProductImageResponse) => {
		setEditingId(String(image.id));
		setSortOrder(String(image.sortOrder ?? 0));
		setAltText(image.altText ?? "");
		setError("");
		setMessage("");
		setMode("edit");
	};

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		setError("");
		setMessage("");

		if (mode === "edit" && editingId) {
			mutation.mutate(() =>
				sellerImageApi.updateImage(shopId, productId, editingId, {
					sortOrder: Number(sortOrder),
					altText: altText.trim() || null,
				}),
			);

			return;
		}

		if (!file) {
			setError("Vui lòng chọn hình ảnh.");
			return;
		}

		if (file.size > 5 * 1024 * 1024) {
			setError("Hình ảnh không được vượt quá 5 MB.");
			return;
		}

		if (!["image/jpeg", "image/png", "image/webp"].includes(file.type)) {
			setError("Chỉ hỗ trợ ảnh JPEG, PNG và WebP.");
			return;
		}

		if ((imageType === 1 || imageType === 2) && !color.trim()) {
			setError("Vui lòng chọn màu sắc cho ảnh thử đồ.");
			return;
		}

		mutation.mutate(() =>
			sellerImageApi.uploadImage(shopId, productId, {
				file,
				imageType,
				color: imageType === 3 ? undefined : color.trim() || undefined,
				isPrimary: imageType === 0 && isPrimary,
				sortOrder: Number(sortOrder),
				altText: altText.trim() || undefined,
			}),
		);
	};

	const handleSetPrimary = (id: string) => {
		setError("");
		setMessage("");

		mutation.mutate(() =>
			sellerImageApi.setPrimaryImage(shopId, productId, id),
		);
	};

	const handleDelete = (id: string) => {
		if (!window.confirm("Bạn có chắc muốn xóa hình ảnh này?")) {
			return;
		}

		setError("");
		setMessage("");

		mutation.mutate(() => sellerImageApi.deleteImage(shopId, productId, id));
	};

	return (
		<div className="card card-primary card-outline mt-3">
			<div className="card-header d-flex align-items-center">
				<h3 className="card-title">Hình ảnh sản phẩm ({images.length})</h3>

				<button
					className="btn btn-sm btn-primary ms-auto"
					disabled={!canEdit || isBusy || mode !== null}
					onClick={handleUpload}
				>
					<i className="bi bi-cloud-upload me-2"></i>
					Thêm hình ảnh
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
							{mode === "upload"
								? "Tải hình ảnh lên"
								: "Cập nhật thông tin hình ảnh"}
						</h5>

						<fieldset disabled={isBusy || !canEdit}>
							<div className="row g-3">
								{mode === "upload" && (
									<>
										<div className="col-md-6">
											<label className="form-label">Hình ảnh *</label>

											<input
												type="file"
												className="form-control"
												accept=".jpg,.jpeg,.png,.webp"
												required
												onChange={(e) => setFile(e.target.files?.[0] ?? null)}
											/>

											<div className="form-text">
												JPEG, PNG, WebP — tối đa 5 MB.
											</div>
										</div>

										<div className="col-md-6">
											<label className="form-label">Loại hình ảnh *</label>

											<select
												className="form-select"
												value={imageType}
												onChange={(e) => {
													setImageType(Number(e.target.value));
													setColor("");
													setIsPrimary(false);
												}}
											>
												<option value={0}>Gallery</option>
												<option value={1}>TryOnFront</option>
												<option value={2}>TryOnBack</option>
												<option value={3}>SizeChart</option>
											</select>
										</div>

										{imageType !== 3 && (
											<div className="col-md-6">
												<label className="form-label">
													Màu sắc
													{imageType === 1 || imageType === 2 ? " *" : ""}
												</label>

												<input
													className="form-control"
													list="product-image-colors"
													value={color}
													maxLength={50}
													required={imageType === 1 || imageType === 2}
													placeholder="VD: BLACK"
													onChange={(e) => setColor(e.target.value)}
												/>

												<datalist id="product-image-colors">
													{colors.map((item) => (
														<option key={item} value={item} />
													))}
												</datalist>
											</div>
										)}
									</>
								)}

								<div className="col-md-6">
									<label className="form-label">Thứ tự hiển thị</label>

									<input
										type="number"
										className="form-control"
										min={0}
										max={2147483647}
										step={1}
										required
										value={sortOrder}
										onChange={(e) => setSortOrder(e.target.value)}
									/>
								</div>

								<div className="col-12">
									<label className="form-label">Văn bản mô tả (Alt text)</label>

									<input
										className="form-control"
										maxLength={255}
										value={altText}
										onChange={(e) => setAltText(e.target.value)}
										placeholder="VD: Áo thun đen mặt trước"
									/>
								</div>

								{mode === "upload" && imageType === 0 && (
									<div className="col-12">
										<div className="form-check">
											<input
												id="image-primary"
												type="checkbox"
												className="form-check-input"
												checked={isPrimary}
												onChange={(e) => setIsPrimary(e.target.checked)}
											/>

											<label
												className="form-check-label"
												htmlFor="image-primary"
											>
												Đặt làm ảnh đại diện
											</label>
										</div>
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
								{isBusy ? "Đang xử lý..." : "Lưu"}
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
					<div>Đang tải hình ảnh...</div>
				) : isError ? (
					<div className="text-danger">Không thể tải danh sách hình ảnh.</div>
				) : images.length === 0 ? (
					<div className="text-secondary">Sản phẩm chưa có hình ảnh.</div>
				) : (
					<div className="table-responsive">
						<table className="table table-bordered table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>Hình ảnh</th>
									<th>Loại ảnh</th>
									<th>Màu sắc</th>
									<th>Thứ tự</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{images.map((image) => (
									<tr key={image.id}>
										<td>
											<img
												src={image.imageUrl}
												alt={image.altText ?? "Hình ảnh sản phẩm"}
												className="rounded border"
												style={{
													width: 80,
													height: 100,
													objectFit: "contain",
												}}
											/>

											{image.isPrimary && (
												<div className="mt-1">
													<span className="badge text-bg-success">
														Ảnh đại diện
													</span>
												</div>
											)}
										</td>

										<td>
											<span
												className={`badge text-bg-${
													image.imageType === "Gallery"
														? "primary"
														: image.imageType === "SizeChart"
															? "secondary"
															: "info"
												}`}
											>
												{image.imageType}
											</span>
										</td>

										<td>{image.color ?? "—"}</td>

										<td>{image.sortOrder}</td>

										<td>
											<div className="d-flex gap-2 flex-wrap">
												<button
													className="btn btn-sm btn-outline-primary"
													disabled={!canEdit || isBusy || mode !== null}
													onClick={() => handleEdit(image)}
												>
													Sửa
												</button>

												{image.imageType === "Gallery" && !image.isPrimary && (
													<button
														className="btn btn-sm btn-outline-success"
														disabled={!canEdit || isBusy || mode !== null}
														onClick={() => handleSetPrimary(String(image.id))}
													>
														Đặt làm ảnh đại diện
													</button>
												)}

												<button
													className="btn btn-sm btn-outline-danger"
													disabled={!canEdit || isBusy || mode !== null}
													onClick={() => handleDelete(String(image.id))}
												>
													<i className="bi bi-trash me-1"></i>
													Xóa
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
