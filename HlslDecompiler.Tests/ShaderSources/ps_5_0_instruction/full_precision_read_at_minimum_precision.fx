float4 bias;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	min16float4 tint : TINT;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	min16float4 r0;
	r0 = i.tint * (min16float4)(i.texcoord) + (min16float4)(bias);
	o = r0;

	return o;
}
