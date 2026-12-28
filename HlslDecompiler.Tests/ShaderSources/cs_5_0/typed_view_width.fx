RWTexture2D<unorm float4> img : register(u0);
RWBuffer<int2> ib : register(u1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = img[sv_dispatchthreadid.xy];
	int2 t1 = ib[sv_dispatchthreadid.x];
	img[sv_dispatchthreadid.xy] = t0.x > 0.5 ? asfloat(t1.xyxy & 1065353216) : t0 * (float)t1.x;
	ib[sv_dispatchthreadid.x] = uint2(asuint(t0.y), (int)t0.z);
}
