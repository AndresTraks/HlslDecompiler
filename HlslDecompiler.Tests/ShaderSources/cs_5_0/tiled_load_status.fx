struct Element
{
	float a;
	int b;
	float2 c;
};

Texture2D tex;
StructuredBuffer<Element> elements : register(t1);
ByteAddressBuffer words : register(t2);
RWBuffer<float4> texels : register(u0);
RWStructuredBuffer<float4> output : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0;
	int4 t1 = int4(asint(elements.Load(sv_dispatchthreadid.x, t0).a), elements.Load(sv_dispatchthreadid.x, t0).b, asint(elements.Load(sv_dispatchthreadid.x, t0).c.x), asint(elements.Load(sv_dispatchthreadid.x, t0).c.y));
	uint t2;
	float4 t3 = tex.Load(int3(sv_dispatchthreadid.xy, 0), int2(0, 0), t2);
	uint t4;
	float t5 = texels.Load(sv_dispatchthreadid.x, t4).x;
	uint t6;
	uint2 t7 = words.Load2(sv_dispatchthreadid.x * 8, t6);
	int t8 = CheckAccessFullyMapped(t0);
	int t9 = CheckAccessFullyMapped(t2);
	float4 t10 = (t9 ? t3 : 1) + (t8 ? float4(asfloat(t1.x), (float)t1.y, asfloat(t1.z), asfloat(t1.w)) : 0);
	output[sv_dispatchthreadid.x] = float4(t10.xy + (float2)t7, t10.z + (float)t6, t10.w) + (float)t4;
}
