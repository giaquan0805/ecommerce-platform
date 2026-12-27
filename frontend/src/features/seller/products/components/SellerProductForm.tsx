import { useState, type FormEvent } from "react";
import {
	type CategoryResponse,
	type CreateProductRequest,
	type SellerProductDetailResponse,
} from "../api/sellerProductApi";

interface SellerProductFormProps {
	categories: CategoryResponse[];
	product?: SellerProductDetailResponse;
	isSubmitting: boolean;
	disabled?: boolean;
	onSubmit: (request: CreateProductRequest) => void;
}

export const SellerProductForm = ({
	categories,
	product,
	isSubmitting,
	disabled = false,
	onSubmit,
}: SellerProductFormProps) => {
	const [name, setName] = useState(product?.name ?? "");
	const [categoryId, setCategoryId] = useState(
		String(product?.categoryId ?? ""),
	);
	const [description, setDescription] = useState(product?.description ?? "");
	const [material, setMaterial] = useState(product?.material ?? "");
	const [gender, setGender] = useState(product?.gender ?? "");

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		onSubmit({
			name: name.trim(),
			categoryId: Number(categoryId),
			description: description.trim() || null,
			material: material.trim() || null,
			gender: gender || null,
		});
	};

	return (
		<div className="card card-primary card-outline">
			<div className="card-header">
				<h3 className="card-title">Thông tin cơ bản</h3>
			</div>

			<form onSubmit={handleSubmit}>
				<div className="card-body">
					<fieldset disabled={disabled || isSubmitting}>
						<div className="mb-3">
							<label className="form-label">Tên sản phẩm *</label>

							<input
								className="form-control"
								value={name}
								required
								maxLength={200}
								onChange={(e) => setName(e.target.value)}
							/>
						</div>

						<div className="row">
							<div className="col-md-6 mb-3">
								<label className="form-label">Danh mục *</label>

								<select
									className="form-select"
									value={categoryId}
									required
									onChange={(e) => setCategoryId(e.target.value)}
								>
									<option value="">Chọn danh mục</option>

									{product?.categoryId != null &&
										!categories.some(
											(category) =>
												String(category.id) === String(product.categoryId),
										) && (
											<option value={String(product.categoryId)} disabled>
												{product.categoryName} (Không hoạt động)
											</option>
										)}

									{categories.map((category) => (
										<option key={category.id} value={String(category.id)}>
											{category.name}
										</option>
									))}
								</select>
							</div>

							<div className="col-md-6 mb-3">
								<label className="form-label">Giới tính</label>

								<select
									className="form-select"
									value={gender}
									onChange={(e) => setGender(e.target.value)}
								>
									<option value="">Không xác định</option>
									<option value="Male">Nam</option>
									<option value="Female">Nữ</option>
									<option value="Unisex">Unisex</option>

									{gender && !["Male", "Female", "Unisex"].includes(gender) && (
										<option value={gender}>{gender}</option>
									)}
								</select>
							</div>
						</div>

						<div className="mb-3">
							<label className="form-label">Chất liệu</label>

							<input
								className="form-control"
								value={material}
								maxLength={100}
								placeholder="Cotton, Polyester..."
								onChange={(e) => setMaterial(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Mô tả sản phẩm</label>

							<textarea
								className="form-control"
								rows={5}
								maxLength={5000}
								value={description}
								onChange={(e) => setDescription(e.target.value)}
							/>
						</div>
					</fieldset>
				</div>

				<div className="card-footer">
					<button
						type="submit"
						className="btn btn-primary"
						disabled={
							disabled ||
							isSubmitting ||
							!name.trim() ||
							!categories.some((category) => String(category.id) === categoryId)
						}
					>
						<i className="bi bi-floppy me-2"></i>
						{isSubmitting
							? "Đang lưu..."
							: product
								? "Lưu thay đổi"
								: "Tạo sản phẩm"}
					</button>
				</div>
			</form>
		</div>
	);
};
