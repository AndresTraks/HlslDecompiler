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
	int4 r0;
	int4 r1;
	int r2;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	{
		uint tiledStatus;
		r0 = asint(tex.Load(r0.xyz, int2(0, 0), tiledStatus));
		r1.x = tiledStatus;
	}
	r1.x = CheckAccessFullyMapped((uint)r1.x) ? -1 : 0;
	r0 = (r1.x != 0) ? r0 : int4(1065353216, 1065353216, 1065353216, 1065353216);
	{
		uint tiledStatus;
		r1 = int4(asint(elements.Load(sv_dispatchthreadid.x, tiledStatus).a), elements.Load(sv_dispatchthreadid.x, tiledStatus).b, asint(elements.Load(sv_dispatchthreadid.x, tiledStatus).c));
		r2 = tiledStatus;
	}
	r2 = CheckAccessFullyMapped((uint)r2.x) ? -1 : 0;
	r1.y = asint((float)r1.y);
	r1 = (r2.x != 0) ? r1 : int4(0, 0, 0, 0);
	r0 = asint(asfloat(r0) + asfloat(r1));
	r1.x = sv_dispatchthreadid.x << 3;
	{
		uint tiledStatus;
		r1.xy = words.Load2(r1.x, tiledStatus);
		r2 = tiledStatus;
	}
	r1.z = CheckAccessFullyMapped((uint)r2.x) ? -1 : 0;
	r1.xy = asint((float2)(uint2)r1.xy);
	r0.xy = asint(asfloat(r0.xy) + asfloat(r1.xy));
	r1.x = asint((float)(uint)r1.z);
	r0.z = asint(asfloat(r0.z) + asfloat(r1.x));
	{
		uint tiledStatus;
		texels.Load(sv_dispatchthreadid.x, tiledStatus);
		r1.x = tiledStatus;
	}
	r1.x = CheckAccessFullyMapped((uint)r1.x) ? -1 : 0;
	r1.x = asint((float)(uint)r1.x);
	r0 = asint(asfloat(r0) + asfloat(r1.x));
	output[sv_dispatchthreadid.x] = asfloat(r0);
}
