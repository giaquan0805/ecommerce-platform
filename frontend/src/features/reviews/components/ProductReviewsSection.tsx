import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Button, Alert, Spinner } from "react-bootstrap";
import { BsStarFill, BsStar, BsPersonCircle } from "react-icons/bs";

import { reviewApi } from "../api/reviewApi";

interface ProductReviewsSectionProps {
	productId: number | string;
	averageRating?: number | string | null;
	reviewCount?: number | string | null;
}

export const ProductReviewsSection = ({
	productId,
	averageRating,
	reviewCount,
}: ProductReviewsSectionProps) => {
	const [page, setPage] = useState(1);

	const [rating, setRating] = useState<number | undefined>(undefined);

	const reviewsQuery = useQuery({
		queryKey: ["product-reviews", productId, page, rating],
		queryFn: () => reviewApi.getProductReviews(productId, page, rating),
	});

	const reviews = reviewsQuery.data?.items ?? [];

	return (
		<section className="product-reviews bg-white rounded p-4 mt-4">
			<h5 className="mb-4">ĐÁNH GIÁ SẢN PHẨM</h5>

			<div className="product-review-summary p-4 mb-4">
				<div className="d-flex flex-wrap align-items-center gap-4">
					<div className="text-center">
						<div className="product-review-score fs-2 fw-semibold"></div>

						<div className="text-warning fs-5">
							{[1, 2, 3, 4, 5].map((star) =>
								star <= Math.round(Number(averageRating ?? 0)) ? (
									<BsStarFill key={star} />
								) : (
									<BsStar key={star} />
								),
							)}
						</div>

						<small className="text-secondary">
							{reviewCount ?? 0} đánh giá
						</small>
					</div>

					<div className="d-flex flex-wrap gap-2">
						{[undefined, 5, 4, 3, 2, 1].map((value) => (
							<Button
								key={value ?? "all"}
								variant="outline-secondary"
								className={rating === value ? "fashion-btn-outline" : undefined}
								aria-pressed={rating === value}
								onClick={() => {
									setRating(value);
									setPage(1);
								}}
							>
								{value === undefined ? "Tất cả" : `${value} sao`}
							</Button>
						))}
					</div>
				</div>
			</div>

			{reviewsQuery.isPending ? (
				<div className="text-center py-4">
					<Spinner animation="border" size="sm" />
				</div>
			) : reviewsQuery.isError ? (
				<Alert variant="danger">Không thể tải đánh giá sản phẩm.</Alert>
			) : reviews.length === 0 ? (
				<div className="text-center text-secondary py-4">
					Chưa có đánh giá nào.
				</div>
			) : (
				reviews.map((review) => (
					<div key={review.id} className="d-flex gap-3 border-bottom py-3">
						{review.customerAvatarUrl ? (
							<img
								src={review.customerAvatarUrl}
								alt={review.customerName ?? "Khách hàng"}
								width={42}
								height={42}
								className="rounded-circle object-fit-cover"
							/>
						) : (
							<BsPersonCircle
								size={42}
								className="text-secondary flex-shrink-0"
							/>
						)}

						<div className="flex-grow-1">
							<div className="fw-semibold">{review.customerName}</div>

							<div className="text-warning my-1">
								{[1, 2, 3, 4, 5].map((star) =>
									star <= Number(review.rating) ? (
										<BsStarFill key={star} />
									) : (
										<BsStar key={star} />
									),
								)}
							</div>

							<small className="text-secondary">
								{review.createdAt
									? new Date(review.createdAt).toLocaleString("vi-VN")
									: ""}
								{" | "}
								Phân loại: {review.color}, {review.size}
							</small>

							{review.comment && (
								<div
									className="mt-2"
									style={{
										whiteSpace: "pre-wrap",
										overflowWrap: "anywhere",
									}}
								>
									{review.comment}
								</div>
							)}

							{review.updatedAt && (
								<small className="text-secondary">Đã chỉnh sửa</small>
							)}
						</div>
					</div>
				))
			)}

			{Number(reviewsQuery.data?.totalPages ?? 0) > 1 && (
				<div className="d-flex justify-content-end align-items-center gap-2 mt-4">
					<Button
						size="sm"
						variant="outline-secondary"
						disabled={!reviewsQuery.data?.hasPreviousPage}
						onClick={() => setPage((prev) => prev - 1)}
					>
						Trước
					</Button>

					<span>
						Trang {page}/{reviewsQuery.data?.totalPages}
					</span>

					<Button
						size="sm"
						variant="outline-secondary"
						disabled={!reviewsQuery.data?.hasNextPage}
						onClick={() => setPage((prev) => prev + 1)}
					>
						Sau
					</Button>
				</div>
			)}
		</section>
	);
};
