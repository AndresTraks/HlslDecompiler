Buffer<float4> b;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	min16float scale : SCALE;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int2 r0;
	min16float2 r1;
	r0.x = (uint)i.texcoord.x;
	r0 = asint(b.Load(r0.x).xy);
	r1 = (float2)r0.xy;
	r1 = r1.xy * i.scale;
	o.xy = r1.xy;
	o.zw = float2(0, 1);

	return o;
}
