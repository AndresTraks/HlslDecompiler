float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float t0 = 0.333333343 * texcoord.z;
	return float4(cos(texcoord.x) + sin(texcoord.x), texcoord.y, 3 * (t0 >= -t0 ? frac(abs(t0)) : -frac(abs(t0))) + texcoord.x * exp2(texcoord.y), (float)((texcoord.w != 0 ? (asint(texcoord.w) & 2139095040) - 1056964608 : 0) >> 23) + asfloat(texcoord.w != 0 ? (asint(texcoord.w) & 8388607) | 1056964608 : 0));
}
