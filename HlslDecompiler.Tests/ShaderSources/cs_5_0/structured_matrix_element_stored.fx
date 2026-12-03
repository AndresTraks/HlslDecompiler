StructuredBuffer<float2x3> columns : register(t0);
RWStructuredBuffer<float2x3> stored : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = float3(transpose(columns[sv_dispatchthreadid.x])[0].x, transpose(columns[sv_dispatchthreadid.x])[0].y, transpose(columns[sv_dispatchthreadid.x])[1].x);
	float t1 = transpose(columns[sv_dispatchthreadid.x])[1].y;
	stored[sv_dispatchthreadid.x]._m00_m10_m01_m11 = 2 * float4(t0, t1);
	float2 t2 = transpose(columns[sv_dispatchthreadid.x])[2];
	stored[sv_dispatchthreadid.x]._m02_m12 = 2 * t2;
}
