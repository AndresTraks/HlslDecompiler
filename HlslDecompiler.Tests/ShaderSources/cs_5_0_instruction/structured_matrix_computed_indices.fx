typedef row_major float3x4 RowMajorElement;

StructuredBuffer<float4x4> columnMajor : register(t0);
StructuredBuffer<RowMajorElement> rowMajor : register(t1);
RWBuffer<float4> output : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int2 r0;
	float4 r1;
	int3 r2;
	r0 = sv_dispatchthreadid.yz << int2(2, 4);
	r1.x = columnMajor[sv_dispatchthreadid.x][r0.x / 4 % 4][r0.x / 4 / 4];
	r2 = r0.xxx + int3(16, 32, 48);
	r0.x = r0.y + r0.x;
	r1.y = columnMajor[sv_dispatchthreadid.x][r2.x / 4 % 4][r2.x / 4 / 4];
	r1.z = columnMajor[sv_dispatchthreadid.x][r2.y / 4 % 4][r2.y / 4 / 4];
	r1.w = columnMajor[sv_dispatchthreadid.x][r2.z / 4 % 4][r2.z / 4 / 4];
	output[sv_dispatchthreadid.x] = r1;
	r1.x = columnMajor[sv_dispatchthreadid.x][r0.x / 4 % 4][r0.x / 4 / 4];
	r1.y = rowMajor[sv_dispatchthreadid.x][r0.x / 4 / 4][r0.x / 4 % 4];
	r0.x = sv_dispatchthreadid.x + 64;
	r1.zw = float2(0, 0);
	output[r0.x] = r1;
}
