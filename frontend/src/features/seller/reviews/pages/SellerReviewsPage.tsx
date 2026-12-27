import { useState } from "react";
import { useQuery } from "@tanstack/react-query";

import { sellerReviewApi } from "../api/sellerReviewApi";
import { useSellerShop } from "../../context/SellerShopContext";

export const SellerReviewsPage = () => {
	const { shopId } = useSellerShop();

	if (!shopId) return <div className="p-3">Vui lòng chọn cửa hàng.</div>;

	return <ReviewContent key={shopId} shopId={shopId} />;
};

const ReviewContent = ({ shopId }: { shopId: string }) => {
	const [page, setPage] = useState(1);
	const [rating, setRating] = useState("");

	const reviewsQuery = useQuery({
		queryKey: ["seller-reviews", shopId, page, rating],
		queryFn: () =>
			sellerReviewApi.getReviews(shopId, {
				Page: page,
				PageSize: 10,
				Rating: rating === "" ? undefined : Number(rating),
			}),
	});

	const data = reviewsQuery.data;

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Đánh giá sản phẩm</h3>

			<div className="card card-outline card-primary">
				<div className="card-header">
					<select
						className="form-select"
						style={{ maxWidth: 250 }}
						value={rating}
						onChange={(e) => {
							setRating(e.target.value);
							setPage(1);
						}}
					>
						<option value="">Tất cả đánh giá</option>
						{[5, 4, 3, 2, 1].map((star) => (
							<option key={star} value={star}>
								{star} sao
							</option>
						))}
					</select>
				</div>

				<div className="card-body p-0 table-responsive">
					{reviewsQuery.isPending ? (
						<div className="p-3">Đang tải...</div>
					) : reviewsQuery.isError ? (
						<div className="p-3 text-danger">Không thể tải đánh giá.</div>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>Sản phẩm</th>
									<th>Khách hàng</th>
									<th>Đánh giá</th>
									<th>Nội dung</th>
									<th>Ngày đánh giá</th>
									<th>Trạng thái</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((review) => (
									<tr key={review.id}>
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

										<td>{review.customerName}</td>

										<td className="text-nowrap">
											<span className="text-warning">
												{"★".repeat(Number(review.rating ?? 0))}
											</span>
											<span className="text-secondary">
												{"☆".repeat(5 - Number(review.rating ?? 0))}
											</span>
										</td>

										<td style={{ minWidth: 180 }}>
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
												{review.isHidden ? "Đã ẩn" : "Hiển thị"}
											</span>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={6} className="text-center py-4">
											Chưa có đánh giá sản phẩm.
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
