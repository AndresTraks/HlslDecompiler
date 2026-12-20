float4x4 wvp;
float4x3 w;
float3 eye;

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
};

struct VS_OUT
{
	float3 texcoord : TEXCOORD;
	float fog : FOG;
	float4 position : POSITION;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	o.texcoord = normalize(mul(i.normal, (float3x3)w));
	o.fog = saturate(0.00999999978 * distance(mul(i.position, w).zxy, eye.zxy));
	o.position = mul(i.position, wvp);

	return o;
}
