import { Skeleton } from "./ui/skeleton";

interface SkeletonLinesProps {
    count?: number;
    className?: string;
}

const SkeletonLines = ({ count = 1, className }: SkeletonLinesProps) => (
    <div className={className} aria-hidden="true">
        {Array.from({ length: count }).map((_, index) => (
            <Skeleton key={index} className="mb-1.5 h-4 w-full" />
        ))}
    </div>
);

export default function SkeletonPage() {
    return (
        <div className="mx-auto w-full max-w-7xl px-4 py-12" role="status" aria-busy="true">
            <div className="mb-12">
                <Skeleton className="h-8 w-full" />
            </div>
            <div className="grid grid-cols-12 gap-6">
                <div className="col-span-12 md:col-span-9">
                    <Skeleton className="mb-12 h-6 w-full" />
                    <SkeletonLines count={3} className="mb-12" />
                    <SkeletonLines count={5} className="mb-12" />
                </div>
                <div className="col-span-12 md:col-span-3">
                    <Skeleton className="mb-4 aspect-square w-full max-w-75 rounded-full" />
                    <SkeletonLines count={3} />
                </div>
            </div>
            <div className="grid grid-cols-12 gap-6">
                <div className="col-span-12 md:col-span-3">
                    <SkeletonLines count={2} className="mb-4" />
                    <Skeleton className="mb-4 aspect-square w-full max-w-75 rounded-full" />
                </div>
                <div className="col-span-12 md:col-span-9">
                    <Skeleton className="mb-12 h-6 w-full" />
                    <SkeletonLines count={4} className="mb-12" />
                    <SkeletonLines count={3} className="mb-12" />
                </div>
            </div>
        </div>
    );
}
