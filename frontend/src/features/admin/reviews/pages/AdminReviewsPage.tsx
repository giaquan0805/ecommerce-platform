import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { isAxiosError } from "axios";

import { adminReviewApi } from "../api/adminReviewApi";
import type { components } from "../../../../shared/api/schema";

type AdminReview = components["schemas"]["AdminReviewResponse"];

export const AdminReviewsPage = () => {
	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [rating, setRating] = useState("");
	const [visibility, setVisibility] = useState("");

	const reviewsQuery = useQuery({
		queryKey: ["admin-reviews", page, rating, visibility],

		queryFn: () =>
			adminReviewApi.getReviews({
				Page: page,
				PageSize: 10,
				Rating: rating === "" ? undefined : Number(rating),
				IsHidden: visibility === "" ? undefined : visibility === "true",
			}),
	});

	const moderationMutation = useMutation({
		mutationFn: async (review: AdminReview) => {
			const id = String(review.id);

			if (review.isHidden) {
				await adminReviewApi.unhideReview(id);
			} else {
				await adminReviewApi.hideReview(id);
			}
		},

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["admin-reviews"],
			});

			queryClient.invalidateQueries({
				queryKey: ["seller-reviews"],
			});

			setPage(1);
		},
	});

	const handleChangeVisibility = (review: AdminReview) => {
		const message = review.isHidden
			? "Bạn có muốn khôi phục đánh giá này?"
			: "Bạn có muốn ẩn đánh giá này khỏi trang sản phẩm?";

		if (window.confirm(message)) {
			moderationMutation.mutate(review);
		}
	};

	const data = reviewsQuery.data;
	const error = moderationMutation.error;

	const errorMessage = isAxiosError(error)
		? error.response?.data?.detail ||
			error.response?.data?.message ||
			"Không thể cập nhật đánh giá."
		: "Không thể cập nhật đánh giá.";

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Quản lý đánh giá sản phẩm</h3>

			{moderationMutation.isError && (
				<div className="alert alert-danger">
					{typeof errorMessage === "string"
						? errorMessage
						: "Không thể cập nhật đánh giá."}
				</div>
			)}

			<div className="card card-outline card-primary">
				<div className="card-header">
					<div className="row g-2">
						<div className="col-md-3">
							<select
								className="form-select"
								value={rating}
								onChange={(e) => {
									setRating(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả số sao</option>

								{[5, 4, 3, 2, 1].map((star) => (
									<option key={star} value={star}>
										{star} sao
									</option>
								))}
							</select>
						</div>

						<div className="col-md-3">
							<select
								className="form-select"
								value={visibility}
								onChange={(e) => {
									setVisibility(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả trạng thái</option>
								<option value="false">Đang hiển thị</option>
								<option value="true">Đã ẩn</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{reviewsQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : reviewsQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải danh sách đánh giá.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>ID</th>
									<th>Sản phẩm</th>
									<th>Cửa hàng</th>
									<th>Khách hàng</th>
									<th>Đánh giá</th>
									<th>Nội dung</th>
									<th>Ngày đánh giá</th>
									<th>Trạng thái</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((review) => (
									<tr key={review.id}>
										<td>#{review.id}</td>

										<td>
											<div className="d-flex align-items-center gap-2">
												{review.productImageUrl && (
													<img
														src={review.productImageUrl}
														alt={review.productName}
														width={55}
														height={55}
														className="rounded object-fit-cover"
													/>
												)}

												<div>
													<div className="fw-semibold">
														{review.productName}
													</div>

													<small className="text-muted">
														{review.color} / {review.size}
													</small>
												</div>
											</div>
										</td>

										<td>{review.shopName}</td>

										<td>
											<strong>{review.customerName}</strong>

											<div className="text-muted small">
												{review.customerEmail}
											</div>
										</td>

										<td className="text-nowrap">
											<span className="text-warning">
												{"★".repeat(Number(review.rating ?? 0))}
											</span>

											<span className="text-secondary">
												{"☆".repeat(5 - Number(review.rating ?? 0))}
											</span>
										</td>

										<td
											style={{
												minWidth: 180,
												maxWidth: 300,
												whiteSpace: "pre-wrap",
												overflowWrap: "anywhere",
											}}
										>
											{review.comment || "Không có nhận xét"}
										</td>

										<td>
											{review.createdAt
												? new Date(review.createdAt).toLocaleString("vi-VN")
												: "—"}
										</td>

										<td>
											<span
												className={`badge ${
													review.isHidden
														? "text-bg-secondary"
														: "text-bg-success"
												}`}
											>
												{review.isHidden ? "Đã ẩn" : "Đang hiển thị"}
											</span>
										</td>

										<td>
											<button
												className={`btn btn-sm ${
													review.isHidden
														? "btn-outline-success"
														: "btn-outline-danger"
												}`}
												disabled={moderationMutation.isPending}
												onClick={() => handleChangeVisibility(review)}
											>
												<i
													className={`bi ${
														review.isHidden ? "bi-eye" : "bi-eye-slash"
													} me-1`}
												/>

												{review.isHidden ? "Khôi phục" : "Ẩn"}
											</button>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={9} className="text-center py-4">
											Không có đánh giá sản phẩm.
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
		</div>
	);
};
