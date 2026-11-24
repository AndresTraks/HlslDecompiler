StructuredBuffer<float4> a : register(t0);
RWByteAddressBuffer o : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = a[sv_dispatchthreadid.x];
	o.Store4(sv_dispatchthreadid.x * 16, asuint(t0 > 0.5 ? t0 : asfloat((uint4)(100 * t0))));
}
