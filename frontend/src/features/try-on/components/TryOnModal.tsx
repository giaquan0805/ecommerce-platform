import { useState, useEffect, useRef } from "react";
import { Modal, Button, Form, Alert, Spinner, Row, Col } from "react-bootstrap";

import { useQuery } from "@tanstack/react-query";

import { useTryOn, useTryOnAvailability } from "../hooks/useTryOn";

import { getTryOnById } from "../api/tryOnApi";
import { TryOnResultImage } from "./TryOnResultImage";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/try-on.css";
import { BsImage, BsInfoCircle, BsStars } from "react-icons/bs";

type TryOnModalProps = {
	productId: number | string;
	productName: string;
	selectedColor: string;
	garmentImage?: string;
	onClose: () => void;
};

export const TryOnModal = ({
	productId,
	productName,
	selectedColor,
	garmentImage,
	onClose,
}: TryOnModalProps) => {
	const [userImage, setUserImage] = useState<File | null>(null);
	const [previewUrl, setPreviewUrl] = useState("");
	const [consentGiven, setConsentGiven] = useState(false);
	const [validationError, setValidationError] = useState("");

	const requestKey = useRef<string | null>(null);

	const availability = useTryOnAvailability(productId, selectedColor);

	const tryOnMutation = useTryOn();

	const initialResult = tryOnMutation.data;
	const isInitiallyProcessing =
		initialResult?.status === "Processing" ||
		initialResult?.status === "Pending";

	const statusQuery = useQuery({
		queryKey: ["try-on-result", initialResult?.id],

		queryFn: () => getTryOnById(initialResult!.id!),

		enabled: Boolean(initialResult?.id && isInitiallyProcessing),

		refetchInterval: (query) => {
			const status = query.state.data?.status;

			return !status || status === "Processing" || status === "Pending"
				? 2000
				: false;
		},
	});

	const result = statusQuery.data ?? initialResult;

	const isProcessing =
		tryOnMutation.isPending ||
		result?.status === "Processing" ||
		result?.status === "Pending";

	useEffect(() => {
		return () => {
			if (previewUrl) {
				URL.revokeObjectURL(previewUrl);
			}
		};
	}, [previewUrl]);

	const handleImageChange = (file?: File) => {
		setValidationError("");
		setUserImage(null);
		setPreviewUrl("");

		requestKey.current = null;
		tryOnMutation.reset();

		if (!file) {
			return;
		}

		const allowedTypes = ["image/jpeg", "image/png", "image/webp"];

		if (!allowedTypes.includes(file.type)) {
			setValidationError("Chỉ hỗ trợ ảnh JPG, PNG và WebP.");

			return;
		}

		if (file.size > 5 * 1024 * 1024) {
			setValidationError("Dung lượng ảnh không được vượt quá 5 MB.");

			return;
		}

		setUserImage(file);
		setPreviewUrl(URL.createObjectURL(file));
	};

	const handleTryOn = () => {
		if (!userImage || !consentGiven) {
			return;
		}

		if (!requestKey.current) {
			requestKey.current = crypto.randomUUID();
		}

		tryOnMutation.mutate({
			productId,
			selectedColor,
			userImage,
			consentGiven,
			requestKey: requestKey.current,
		});
	};

	const handleNewRequest = () => {
		requestKey.current = null;
		tryOnMutation.reset();
		void availability.refetch();
	};

	return (
		<Modal
			className="try-on-modal"
			show
			scrollable
			onHide={onClose}
			size="lg"
			centered
			backdrop={tryOnMutation.isPending ? "static" : true}
			keyboard={!tryOnMutation.isPending}
		>
			<Modal.Header closeButton={!tryOnMutation.isPending}>
				<Modal.Title className="d-flex align-items-center gap-2">
					<BsStars size={23} />
					AI Virtual Try-On
				</Modal.Title>
			</Modal.Header>

			<Modal.Body>
				<h5>{productName}</h5>
				<p>Màu sắc: {selectedColor}</p>

				{availability.isPending && (
					<Alert variant="info">Đang kiểm tra khả năng thử đồ...</Alert>
				)}

				{availability.isError && (
					<Alert variant="danger">Không thể kiểm tra khả năng thử đồ.</Alert>
				)}

				{availability.data?.isAvailable === false && (
					<Alert variant="warning">
						{availability.data.reason || "Hiện không thể sử dụng AI Try-On."}
					</Alert>
				)}

				<Row className="g-3 mb-4">
					<Col md={6}>
						<h6>Ảnh của bạn</h6>

						<div className="try-on-image-box">
							{previewUrl ? (
								<img src={previewUrl} alt="Ảnh của bạn" />
							) : (
								<div className="try-on-placeholder">
									<BsImage size={42} />

									<strong>Chưa chọn ảnh</strong>

									<small>JPG, PNG hoặc WebP</small>
								</div>
							)}
						</div>
					</Col>

					<Col md={6}>
						<h6>Ảnh sản phẩm</h6>

						<div className="try-on-image-box">
							{garmentImage && <img src={garmentImage} alt={productName} />}
						</div>
					</Col>
				</Row>

				<Form.Group className="mb-3">
					<Form.Label>Tải ảnh của bạn</Form.Label>

					<Form.Control
						type="file"
						accept=".jpg,.jpeg,.png,.webp"
						disabled={isProcessing}
						onChange={(event) => {
							const input = event.target as HTMLInputElement;

							handleImageChange(input.files?.[0]);
						}}
					/>

					<Form.Text>JPG, PNG hoặc WebP, tối đa 5 MB.</Form.Text>
				</Form.Group>

				<div className="try-on-tips">
					<BsInfoCircle size={20} />

					<div>
						<strong>Mẹo để có kết quả tốt hơn</strong>

						<p className="mb-0 mt-1">
							Sử dụng ảnh rõ nét, đủ sáng và nhìn thẳng về phía máy ảnh.
						</p>
					</div>
				</div>

				<Form.Check
					className="mb-3"
					checked={consentGiven}
					disabled={isProcessing}
					onChange={(event) => setConsentGiven(event.target.checked)}
					label="Tôi đồng ý cho hệ thống xử lý ảnh của mình để phục vụ tính năng AI thử đồ."
				/>

				{validationError && <Alert variant="danger">{validationError}</Alert>}

				{tryOnMutation.isError && (
					<Alert variant="danger">{getApiError(tryOnMutation.error)}</Alert>
				)}

				{isProcessing && (
					<Alert variant="info">
						<Spinner size="sm" className="me-2" />
						AI đang xử lý ảnh. Vui lòng chờ...
					</Alert>
				)}

				{statusQuery.isError && (
					<Alert variant="warning">Chưa thể kiểm tra trạng thái xử lý.</Alert>
				)}

				{result?.status === "Succeeded" && result.id && (
					<div className="try-on-result">
						<h5>Kết quả thử đồ</h5>

						<TryOnResultImage key={result.id} id={result.id} />

						<small className="d-block mt-3 text-muted">
							Hình ảnh AI mang tính chất tham khảo, không đảm bảo độ vừa vặn
							thực tế.
						</small>
					</div>
				)}

				{(result?.status === "Failed" || result?.status === "TimedOut") && (
					<Alert variant="danger">
						{result.errorMessage || "Thử đồ không thành công."}
					</Alert>
				)}
			</Modal.Body>

			<Modal.Footer>
				<Button
					variant="secondary"
					onClick={onClose}
					disabled={tryOnMutation.isPending}
				>
					Đóng
				</Button>

				{result && !isProcessing ? (
					<Button className="fashion-btn-primary" onClick={handleNewRequest}>
						Tạo lượt thử mới
					</Button>
				) : (
					<Button
						className="fashion-btn-primary"
						onClick={handleTryOn}
						disabled={
							!userImage ||
							!consentGiven ||
							!availability.data?.isAvailable ||
							isProcessing ||
							Boolean(result)
						}
					>
						Thử đồ ngay
					</Button>
				)}
			</Modal.Footer>
		</Modal>
	);
};
