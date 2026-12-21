typedef row_major float2x3 RowsElement;
typedef row_major float2x3 StoredElement;

StructuredBuffer<float2x3> columns : register(t0);
StructuredBuffer<RowsElement> rows : register(t1);
RWStructuredBuffer<StoredElement> stored : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = columns[sv_dispatchthreadid.x]._m11_m12;
	float3 t1 = rows[sv_dispatchthreadid.x]._m01_m00_m10;
	float3 t2 = columns[sv_dispatchthreadid.x]._m00_m10_m01;
	float t3 = rows[sv_dispatchthreadid.x][0].z;
	float t4 = transpose(columns[sv_dispatchthreadid.x])[2].x;
	stored[sv_dispatchthreadid.x]._m00_m01_m02_m10 = float4(t1.yx + t2.xz, t3 + t4, t1.z + t2.y);
	float t5 = rows[sv_dispatchthreadid.x][1].z;
	float t6 = rows[sv_dispatchthreadid.x][1].y;
	stored[sv_dispatchthreadid.x]._m11_m12 = float2(t6, t5) + t0;
	result[sv_dispatchthreadid.x] = float4(t1.x, t5, t1.z * t2.z, rows[sv_dispatchthreadid.x + 1][1].y);
}
