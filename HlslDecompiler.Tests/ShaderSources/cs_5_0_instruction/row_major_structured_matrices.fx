typedef row_major float2x3 RowsElement;
typedef row_major float2x3 StoredElement;

StructuredBuffer<float2x3> columns : register(t0);
StructuredBuffer<RowsElement> rows : register(t1);
RWStructuredBuffer<StoredElement> stored : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.xyz = asint(float3(transpose(columns[sv_dispatchthreadid.x])[1].y, transpose(columns[sv_dispatchthreadid.x])[2].x, transpose(columns[sv_dispatchthreadid.x])[2].y));
	r1.w = asfloat(r0.y);
	r1.xyz = float3(transpose(columns[sv_dispatchthreadid.x])[0].x, transpose(columns[sv_dispatchthreadid.x])[0].y, transpose(columns[sv_dispatchthreadid.x])[1].x);
	r2 = float4(rows[sv_dispatchthreadid.x][0].y, rows[sv_dispatchthreadid.x][0].x, rows[sv_dispatchthreadid.x][0].z, rows[sv_dispatchthreadid.x][1].x);
	r3 = r1.xzwy + r2.yxzw;
	r2.z = r1.z * r2.w;
	stored[sv_dispatchthreadid.x]._m00_m01_m02_m10 = r3;
	r0.yw = asint(rows[sv_dispatchthreadid.x][1].yz);
	r0.xy = asint(asfloat(r0.yw) + asfloat(r0.xz));
	r2.y = asfloat(r0.w);
	stored[sv_dispatchthreadid.x]._m11_m12 = asfloat(r0.xy);
	r0.x = sv_dispatchthreadid.x + 1;
	r2.w = rows[r0.x][1].y;
	result[sv_dispatchthreadid.x] = r2;
}
