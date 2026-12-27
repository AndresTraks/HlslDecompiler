StructuredBuffer<float4> i : register(t0);
RWStructuredBuffer<float4> o : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = i[sv_dispatchthreadid.x + 4];
	float4 t1 = i[sv_dispatchthreadid.x];
	o[sv_dispatchthreadid.x] = 2 * (t1.w < t0.w ? t0 : t1) + (t1.w < t0.w ? t1 : t0);
}
