StructuredBuffer<float4> i : register(t0);
RWStructuredBuffer<float4> o : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x + 4;
	float4 t1 = i[sv_dispatchthreadid.x];
	float4 t2 = i[t0];
	o[sv_dispatchthreadid.x] = 2 * (t1.w < t2.w ? t2 : t1) + (t1.w < t2.w ? t1 : t2);
}
