float4 params;
sampler2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = tex2D(t, i.texcoord.xy);
	r1.x = -r0.w + params.x;
	r0 = r0 * i.color;
	r0 = (r1.x >= 0) ? i.color : r0;
	r1.x = r0.w + -params.y;
	r1.yzw = r0.xyz * 0.5;
	o.xyz = (r1.xxx >= 0) ? r0.xyz : r1.yzw;
	o.w = r0.w;

	return o;
}
