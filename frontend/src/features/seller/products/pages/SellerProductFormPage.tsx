import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	sellerProductApi,
	type CreateProductRequest,
} from "../api/sellerProductApi";
import { SellerProductForm } from "../components/SellerProductForm";
import { useSellerShop } from "../../context/SellerShopContext";
import { getApiError } from "../../../../shared/utils/getApiError";
import { SellerVariantsSection } from "../components/SellerVariantsSection";
import { SellerImagesSection } from "../components/SellerImagesSection";
import { SellerProductActions } from "../components/SellerProductActions";

export const SellerProductFormPage = () => {
	const { id } = useParams();
	const { shopId, selectedShop, isLoading } = useSellerShop();

	const navigate = useNavigate();
	const queryClient = useQueryClient();

	const [message, setMessage] = useState("");
	const [error, setError] = useState("");

	const isEditing = Boolean(id);
	const shopQuery = `?shopId=${shopId}`;

	const categoriesQuery = useQuery({
		queryKey: ["seller-categories"],
		queryFn: sellerProductApi.getCategories,
	});

	const productQuery = useQuery({
		queryKey: ["seller-product", shopId, id],
		queryFn: () => sellerProductApi.getProductById(shopId!, id!),
		enabled: Boolean(shopId && id),
	});

	const product = productQuery.data;

	const saveMutation = useMutation({
		mutationFn: (request: CreateProductRequest) =>
			id
				? sellerProductApi.updateProduct(shopId!, id, request)
				: sellerProductApi.createProduct(shopId!, request),

		onSuccess: async (result) => {
			queryClient.setQueryData(
				["seller-product", shopId, String(result.id)],
				result,
			);

			await queryClient.invalidateQueries({
				queryKey: ["seller-products", shopId],
			});

			if (!isEditing) {
				navigate(`/seller/products/${result.id}${shopQuery}`, {
					replace: true,
				});
			}

			setError("");
			setMessage("Lưu sản phẩm thành công.");
		},

		onError: (error) => {
			setMessage("");
			setError(getApiError(error));
		},
	});

	if (isLoading) {
		return <div className="p-3">Đang tải cửa hàng...</div>;
	}

	if (!shopId) {
		return (
			<div className="alert alert-warning m-3">Vui lòng chọn cửa hàng.</div>
		);
	}

	if (categoriesQuery.isPending || (isEditing && productQuery.isPending)) {
		return <div className="p-3">Đang tải dữ liệu...</div>;
	}

	if (categoriesQuery.isError || (isEditing && productQuery.isError)) {
		return (
			<div className="alert alert-danger m-3">
				Không thể tải thông tin sản phẩm hoặc danh mục.
			</div>
		);
	}

	const canEdit =
		selectedShop?.status === "Active" && product?.status !== "Archived";

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid">
					<div className="d-flex justify-content-between align-items-center">
						<h1 className="mb-0 fs-3">
							{isEditing ? "Quản lý sản phẩm" : "Thêm sản phẩm"}
						</h1>

						<Link
							to={`/seller/products${shopQuery}`}
							className="btn btn-outline-secondary"
						>
							<i className="bi bi-arrow-left me-2"></i>
							Quay lại
						</Link>
					</div>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					{message && <div className="alert alert-success">{message}</div>}

					{error && <div className="alert alert-danger">{error}</div>}

					{!canEdit && (
						<div className="alert alert-warning">
							Không thể chỉnh sửa sản phẩm ở trạng thái hiện tại.
						</div>
					)}

					{id && product && (
						<SellerProductActions
							key={`${shopId}-${id}-actions`}
							shopId={shopId}
							productId={id}
							product={product}
							canEdit={canEdit}
						/>
					)}

					<SellerProductForm
						key={`${shopId}-${id ?? "new"}-form`}
						categories={categoriesQuery.data ?? []}
						product={product}
						disabled={!canEdit}
						isSubmitting={saveMutation.isPending}
						onSubmit={(request) => {
							setError("");
							setMessage("");
							saveMutation.mutate(request);
						}}
					/>

					{id && product && (
						<SellerVariantsSection
							key={`${shopId}-${id}-variants`}
							shopId={shopId}
							productId={id}
							canEdit={canEdit}
						/>
					)}

					{id && product && (
						<SellerImagesSection
							key={`${shopId}-${id}-images`}
							shopId={shopId}
							productId={id}
							canEdit={canEdit}
						/>
					)}
				</div>
			</div>
		</>
	);
};
