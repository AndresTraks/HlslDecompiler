float4x4 wvp;
float4 k;

struct VS_IN
{
	float4 position : POSITION;
	float4 color : COLOR;
};

struct VS_OUT
{
	float4 position : POSITION;
	float4 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float2 t0 = (i.color.xy < 0) ? 1 : 0;
	o.position = mul(i.position, wvp);
	o.color = float4(lerp(k.z, lerp(k.y, k.x, t0.y), t0.x), clamp(i.color.x, k.x, max(i.color.y, k.y)), lerp(k.x, k.y, i.color.w) * step(k.z, i.color.z), -(i.color.x - i.color.y) * (k.w - i.color.z));

	return o;
}
