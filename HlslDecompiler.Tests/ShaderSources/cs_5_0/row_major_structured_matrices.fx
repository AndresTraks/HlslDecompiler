typedef row_major float2x3 RowsElement;
typedef row_major float2x3 StoredElement;

StructuredBuffer<float2x3> columns : register(t0);
StructuredBuffer<RowsElement> rows : register(t1);
RWStructuredBuffer<StoredElement> stored : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = float2(transpose(columns[sv_dispatchthreadid.x])[1].y, transpose(columns[sv_dispatchthreadid.x])[2].y);
	float3 t1 = float3(rows[sv_dispatchthreadid.x][0].y, rows[sv_dispatchthreadid.x][0].x, rows[sv_dispatchthreadid.x][1].x);
	float3 t2 = float3(transpose(columns[sv_dispatchthreadid.x])[0].x, transpose(columns[sv_dispatchthreadid.x])[0].y, transpose(columns[sv_dispatchthreadid.x])[1].x);
	float t3 = rows[sv_dispatchthreadid.x][0].z;
	float t4 = transpose(columns[sv_dispatchthreadid.x])[2].x;
	stored[sv_dispatchthreadid.x]._m00_m01_m02_m10 = float4(t2.xz + t1.yx, t4 + t3, t2.y + t1.z);
	float t5 = rows[sv_dispatchthreadid.x][1].z;
	float t6 = rows[sv_dispatchthreadid.x][1].y;
	stored[sv_dispatchthreadid.x]._m11_m12 = float2(t6, t5) + t0;
	result[sv_dispatchthreadid.x] = float4(t1.x, t5, t2.z * t1.z, rows[sv_dispatchthreadid.x + 1][1].y);
}
