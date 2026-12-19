float4 packing;

SamplerState samp;
Texture2D source;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float2 t0 = source.Sample(samp, texcoord).xy;
	int2 t1 = asint(t0 * packing.x);
	int2 t2 = int2(asint(t0.x * packing.x), t1.y);
	int4 t3 = int4(t2.y & int2(8388607, 2147483647), t1.x & int2(8388607, 2147483647));
	int2 t4 = 113 - int2(((uint)t2.y >> 23) & 255, ((uint)t1.x >> 23) & 255);
	int t5 = ((((t2.y & 2139095040) == 2139095040 ? t3.x ? ((t2.y | (((uint)t2.y >> 3) | ((uint)t2.y >> 13))) & 1023) + 31744 : 31744 : (uint)t3.y > 1207951360 ? 31743 : (uint)t3.y < 947912704 ? (t4.x < 24 ? (uint)t3.x + 8388608 >> t4.x : 0) >> 13 : (uint)t3.y - 939524096 >> 13) & 32767) + (((uint)t2.y >> 16) & 32768)) * 65536;
	int t6 = (uint)t5 >> 16;
	int2 t7 = t6 & int2(31744, 1023);
	int t8 = (t6 * 8192) & 8380416;
	int t9 = (uint)t7.y >> 8;
	uint t10 = t9 ? t9 : t7.y;
	uint t11 = t10 >> 4;
	int2 t12 = t11 ? int2(t11, t9 ? 12 : 4) : int2(t10, t9 ? 8 : 0);
	uint t13 = (uint)t12.x >> 2;
	int t14 = t13 ? t12.y + 2 : t12.y;
	int t15 = t7.y ? 10 - ((t13 ? t13 : t12.x) >> 1 ? t14 + 1 : t14) : 11;
	int t16 = (((t1.x & 2139095040) == 2139095040 ? t3.z ? ((t2.x | (((uint)t2.x >> 3) | ((uint)t2.x >> 13))) & 1023) + 31744 : 31744 : (uint)t3.w > 1207951360 ? 31743 : (uint)t3.w < 947912704 ? (t4.y < 24 ? (uint)t3.z + 8388608 >> t4.y : 0) >> 13 : (uint)t3.w - 939524096 >> 13) & 32767) + (((uint)t1.x >> 16) & 32768);
	int t17 = t5 + t16;
	int3 t18 = t17 & int3(65535, 31744, 1023);
	int t19 = (t18.x * 8192) & 8380416;
	int t20 = (uint)t18.z >> 8;
	uint t21 = t20 ? t20 : t18.z;
	uint t22 = t21 >> 4;
	uint t23 = t22 ? t22 : t21;
	uint t24 = t23 >> 2;
	int t25 = t22 ? t20 ? 12 : 4 : t20 ? 8 : 0;
	int t26 = t24 ? t25 + 2 : t25;
	int t27 = t18.z ? 10 - ((t24 ? t24 : t23) >> 1 ? t26 + 1 : t26) : 11;
	return float4(asfloat(((t16 * 65536) & -2147483648) + ((t18.y ? t18.y == 31744 ? t19 + 2139095040 : ((((uint)t18.x >> 10) * 8388608) & 260046848) + 939524096 + t19 : t18.z ? 947912704 - (t27 * 8388608) + (((t18.z << t27) * 8192) & 8380416) : 0) & 2147475456)), asfloat(((t7.x ? t7.x == 31744 ? t8 + 2139095040 : ((((uint)t6 >> 10) * 8388608) & 260046848) + 939524096 + t8 : t7.y ? 947912704 - (t15 * 8388608) + (((t7.y << t15) * 8192) & 8380416) : 0) & 2147475456) + (t5 & -2147483648)), asfloat(t17) * packing.y, 1);
}
