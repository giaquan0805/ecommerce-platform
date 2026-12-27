import { useState } from "react";
import { Button, Modal, Form, Alert } from "react-bootstrap";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { BsStarFill, BsStar } from "react-icons/bs";
import { isAxiosError } from "axios";

import { reviewApi } from "../api/reviewApi";
import type { CustomerReviewResponse } from "../api/reviewApi";
import type { components } from "../../../shared/api/schema";

type OrderItem = components["schemas"]["OrderItemResponse"];

interface OrderItemReviewButtonProps {
	item: OrderItem;
}

interface ReviewFormProps {
	item: OrderItem;
	review?: CustomerReviewResponse;
	onClose: () => void;
}

const ReviewForm = ({ item, review, onClose }: ReviewFormProps) => {
	const queryClient = useQueryClient();

	const [rating, setRating] = useState(Number(review?.rating ?? 5));
	const [comment, setComment] = useState(review?.comment ?? "");

	const mutation = useMutation({
		mutationFn: async () => {
			if (item.reviewId != null) {
				return reviewApi.update(item.reviewId, {
					rating,
					comment: comment.trim(),
				});
			}

			return reviewApi.create({
				orderItemId: item.id,
				rating,
				comment: comment.trim(),
			});
		},

		onSuccess: async () => {
			await queryClient.invalidateQueries();
			onClose();
		},
	});

	return (
		<Form
			onSubmit={(e) => {
				e.preventDefault();
				mutation.mutate();
			}}
		>
			<Modal.Body>
				<div className="d-flex align-items-center gap-3 mb-4">
					{item.productImageUrl && (
						<img
							src={item.productImageUrl}
							alt={item.productName}
							width={70}
							height={70}
							className="rounded border object-fit-cover"
						/>
					)}

					<div>
						<div className="fw-semibold">{item.productName}</div>

						<small className="text-secondary">
							Phân loại: {item.color}, {item.size}
						</small>
					</div>
				</div>

				{review?.isHidden && (
					<Alert variant="warning">
						Đánh giá này đang bị quản trị viên ẩn.
					</Alert>
				)}

				<div className="text-center mb-4">
					<div className="mb-2">Chất lượng sản phẩm</div>

					<div className="d-flex justify-content-center gap-2">
						{[1, 2, 3, 4, 5].map((star) => (
							<button
								key={star}
								type="button"
								className="border-0 bg-transparent text-warning fs-2"
								aria-label={`Đánh giá ${star} sao`}
								aria-pressed={star === rating}
								onClick={() => setRating(star)}
							>
								{star <= rating ? <BsStarFill /> : <BsStar />}
							</button>
						))}
					</div>

					<div className="text-secondary mt-2">
						{
							[
								"Rất tệ",
								"Không hài lòng",
								"Bình thường",
								"Hài lòng",
								"Tuyệt vời",
							][rating - 1]
						}
					</div>
				</div>

				<Form.Group>
					<Form.Label>Nội dung đánh giá</Form.Label>

					<Form.Control
						as="textarea"
						rows={5}
						maxLength={2000}
						value={comment}
						placeholder="Chia sẻ cảm nhận của bạn về sản phẩm..."
						onChange={(e) => setComment(e.target.value)}
					/>

					<div className="text-end text-secondary small mt-1">
						{comment.length}/2000
					</div>
				</Form.Group>

				{mutation.isError && (
					<Alert variant="danger" className="mt-3">
						{isAxiosError(mutation.error)
							? (mutation.error.response?.data?.message ??
								mutation.error.response?.data?.title ??
								"Không thể lưu đánh giá.")
							: "Không thể lưu đánh giá."}
					</Alert>
				)}
			</Modal.Body>

			<Modal.Footer>
				<Button
					variant="secondary"
					onClick={onClose}
					disabled={mutation.isPending}
				>
					Hủy
				</Button>

				<Button type="submit" variant="warning" disabled={mutation.isPending}>
					{mutation.isPending ? "Đang lưu..." : "Gửi đánh giá"}
				</Button>
			</Modal.Footer>
		</Form>
	);
};

export const OrderItemReviewButton = ({ item }: OrderItemReviewButtonProps) => {
	const [show, setShow] = useState(false);

	const isEditing = item.reviewId != null;

	const reviewQuery = useQuery({
		queryKey: ["my-review", item.reviewId],
		queryFn: () => reviewApi.getMyReview(item.reviewId!),
		enabled: show && isEditing,
	});

	if (!item.canReview && !isEditing) {
		return null;
	}

	return (
		<>
			<Button size="sm" variant="outline-warning" onClick={() => setShow(true)}>
				<BsStar className="me-1" />

				{isEditing ? "Sửa đánh giá" : "Đánh giá"}
			</Button>

			<Modal show={show} onHide={() => setShow(false)} centered>
				<Modal.Header closeButton>
					<Modal.Title>
						{isEditing ? "Chỉnh sửa đánh giá" : "Đánh giá sản phẩm"}
					</Modal.Title>
				</Modal.Header>

				{isEditing && reviewQuery.isPending ? (
					<Modal.Body>Đang tải đánh giá...</Modal.Body>
				) : isEditing && reviewQuery.isError ? (
					<Modal.Body>
						<Alert variant="danger">Không thể tải đánh giá.</Alert>
					</Modal.Body>
				) : show ? (
					<ReviewForm
						item={item}
						review={isEditing ? reviewQuery.data : undefined}
						onClose={() => setShow(false)}
					/>
				) : null}
			</Modal>
		</>
	);
};
