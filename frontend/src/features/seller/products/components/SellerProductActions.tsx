import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
	sellerProductApi,
	type SellerProductDetailResponse,
} from "../api/sellerProductApi";
import { getProductStatus } from "../utils/productStatus";
import { getApiError } from "../../../../shared/utils/getApiError";

interface SellerProductActionsProps {
	shopId: string;
	productId: string;
	product: SellerProductDetailResponse;
	canEdit: boolean;
}

export const SellerProductActions = ({
	shopId,
	productId,
	product,
	canEdit,
}: SellerProductActionsProps) => {
	const queryClient = useQueryClient();

	const [error, setError] = useState("");
	const [message, setMessage] = useState("");

	const status = getProductStatus(product.status);

	const isDraft = product.status === "Draft";
	const isActive = product.status === "Active";
	const isHidden = product.status === "Hidden";

	const publishRequirements = [
		{
			label: "Danh mục đang hoạt động",
			satisfied: Boolean(product.isCategoryActive),
		},
		{
			label: "Có ít nhất một biến thể hoạt động",
			satisfied: Number(product.activeVariantCount ?? 0) > 0,
		},
		{
			label: "Có ảnh đại diện",
			satisfied: Boolean(product.primaryImageUrl),
		},
		{
			label: "Không bị Admin khóa",
			satisfied: !product.isBlockedByAdmin,
		},
	];

	const canPublish =
		canEdit && publishRequirements.every((item) => item.satisfied);

	const mutation = useMutation({
		mutationFn: (action: () => Promise<void>) => action(),

		onSuccess: async () => {
			await queryClient.invalidateQueries();

			setError("");
			setMessage("Cập nhật trạng thái thành công.");
		},

		onError: (error) => {
			setMessage("");
			setError(getApiError(error));
		},
	});

	const executeAction = (action: () => Promise<void>) => {
		setError("");
		setMessage("");
		mutation.mutate(action);
	};

	const handleArchive = () => {
		const confirmed = window.confirm(
			"Sau khi lưu trữ, bạn sẽ không thể chỉnh sửa hoặc đăng bán lại sản phẩm này. Bạn có chắc chắn không?",
		);

		if (confirmed) {
			executeAction(() => sellerProductApi.archiveProduct(shopId, productId));
		}
	};

	const isBusy = mutation.isPending;

	return (
		<div className="card card-primary card-outline mb-3">
			<div className="card-header">
				<h3 className="card-title">Trạng thái sản phẩm</h3>
			</div>

			<div className="card-body">
				{error && <div className="alert alert-danger">{error}</div>}

				{message && <div className="alert alert-success">{message}</div>}

				{product.isBlockedByAdmin && (
					<div className="alert alert-danger">
						<strong>Sản phẩm bị Admin khóa.</strong>

						{product.blockReason && <div>Lý do: {product.blockReason}</div>}
					</div>
				)}

				<div className="d-flex align-items-center justify-content-between gap-2 mb-3">
					<div className="d-flex align-items-center gap-2">
						<strong>Trạng thái:</strong>

						<span className={`badge text-bg-${status.color}`}>
							{status.label}
						</span>
					</div>

					{isActive && (
						<button
							className="btn btn-warning"
							disabled={!canEdit || isBusy}
							onClick={() =>
								executeAction(() =>
									sellerProductApi.unpublishProduct(shopId, productId),
								)
							}
						>
							<i className="bi bi-eye-slash me-2"></i>
							Ngừng bán
						</button>
					)}
				</div>

				{(isDraft || isHidden) && (
					<div className="border rounded p-3 mb-3">
						<strong>Điều kiện đăng bán</strong>

						<ul className="list-unstyled mt-2 mb-0">
							{publishRequirements.map((item) => (
								<li key={item.label} className="mb-1">
									<i
										className={`bi me-2 ${
											item.satisfied
												? "bi-check-circle-fill text-success"
												: "bi-x-circle-fill text-danger"
										}`}
									></i>

									{item.label}
								</li>
							))}
						</ul>
					</div>
				)}

				<div className="d-flex gap-2 flex-wrap">
					{(isDraft || isHidden) && (
						<button
							className="btn btn-success"
							disabled={!canPublish || isBusy}
							onClick={() =>
								executeAction(() =>
									sellerProductApi.publishProduct(shopId, productId),
								)
							}
						>
							<i className="bi bi-shop me-2"></i>
							Đăng bán
						</button>
					)}

					{(isDraft || isHidden) && (
						<button
							className="btn btn-outline-danger"
							disabled={!canEdit || isBusy}
							onClick={handleArchive}
						>
							<i className="bi bi-archive me-2"></i>
							Lưu trữ
						</button>
					)}
				</div>

				<hr />

				<div className="d-flex align-items-center justify-content-between gap-3">
					<div>
						<h5 className="mb-1">
							<i className="bi bi-stars me-2"></i>
							AI Try-On
						</h5>

						<span
							className={`badge text-bg-${
								product.isTryOnEnabled ? "success" : "secondary"
							}`}
						>
							{product.isTryOnEnabled ? "Đang bật" : "Đang tắt"}
						</span>

						<p className="text-secondary small mt-2 mb-0">
							Mỗi màu sắc của biến thể đang hoạt động phải có ảnh TryOnFront
							tương ứng.
						</p>
					</div>

					<button
						className={`btn ${
							product.isTryOnEnabled
								? "btn-outline-danger"
								: "btn-outline-success"
						}`}
						disabled={!canEdit || isBusy}
						onClick={() =>
							executeAction(() =>
								product.isTryOnEnabled
									? sellerProductApi.disableTryOn(shopId, productId)
									: sellerProductApi.enableTryOn(shopId, productId),
							)
						}
					>
						{product.isTryOnEnabled ? "Tắt AI Try-On" : "Bật AI Try-On"}
					</button>
				</div>

				{isBusy && <div className="text-secondary mt-2">Đang xử lý...</div>}
			</div>
		</div>
	);
};
