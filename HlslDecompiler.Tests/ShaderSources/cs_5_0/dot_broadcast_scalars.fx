StructuredBuffer<float2> s : register(t0);
RWStructuredBuffer<float> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = s[sv_dispatchthreadid.x];
	o[sv_dispatchthreadid.x] = saturate(2 * sqrt(t0.x) * dot(t0, float2(0.5, 0.25)) - t0.y);
}
