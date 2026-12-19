RWTexture2D<unorm float4> img : register(u0);
RWBuffer<int2> ib : register(u1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = img[sv_dispatchthreadid.xy].yz;
	int2 t1 = ib[sv_dispatchthreadid.x].xy;
	float2 t2 = img[sv_dispatchthreadid.xy].xw;
	img[sv_dispatchthreadid.xy] = t2.x > 0.5 ? asfloat(t1.xyxy & 1065353216) : float4(t2.x, t0, t2.y) * (float)t1.x;
	ib[sv_dispatchthreadid.x] = uint2(asuint(t0.x), (int)t0.y);
}
