typedef row_major float2x3 RowsElement;
typedef row_major float2x3 StoredElement;

StructuredBuffer<float2x3> columns : register(t0);
StructuredBuffer<RowsElement> rows : register(t1);
RWStructuredBuffer<StoredElement> stored : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = columns[sv_dispatchthreadid.x]._m11_m02_m12;
	float4 t1 = rows[sv_dispatchthreadid.x]._m01_m00_m02_m10;
	float3 t2 = columns[sv_dispatchthreadid.x]._m00_m10_m01;
	stored[sv_dispatchthreadid.x]._m00_m01_m02_m10 = float4(t2.xz, t0.y, t2.y) + t1.yxzw;
	float2 t3 = rows[sv_dispatchthreadid.x][1].yz;
	stored[sv_dispatchthreadid.x]._m11_m12 = t0.xz + t3;
	result[sv_dispatchthreadid.x] = float4(t1.x, t3.y, t1.w * t2.z, rows[sv_dispatchthreadid.x + 1][1].y);
}
