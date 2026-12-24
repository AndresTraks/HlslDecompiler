typedef row_major float3x4 RowMajorElement;

StructuredBuffer<float4x4> columnMajor : register(t0);
StructuredBuffer<RowMajorElement> rowMajor : register(t1);
RWBuffer<float4> output : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.y * 4 + sv_dispatchthreadid.z * 16;
	output[sv_dispatchthreadid.x] = float4(columnMajor[sv_dispatchthreadid.x][sv_dispatchthreadid.y][0], float3(columnMajor[sv_dispatchthreadid.x][sv_dispatchthreadid.y][1], columnMajor[sv_dispatchthreadid.x][sv_dispatchthreadid.y][2], columnMajor[sv_dispatchthreadid.x][sv_dispatchthreadid.y][3]));
	output[sv_dispatchthreadid.x + 64] = float4(columnMajor[sv_dispatchthreadid.x][sv_dispatchthreadid.y][sv_dispatchthreadid.z], rowMajor[sv_dispatchthreadid.x][sv_dispatchthreadid.z][sv_dispatchthreadid.y], 0, 0);
}
