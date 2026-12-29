struct PS_OUT
{
	float4 sv_target : SV_Target;
	uint sv_coverage : SV_Coverage;
};

PS_OUT main(float4 texcoord : TEXCOORD)
{
	PS_OUT o;

	uint t0 = (uint)(4 * texcoord.w);
	int t1 = 0;
	for (uint i = 0; i < t0; i++) {
		t1 |= 1 << i;
	}
	o.sv_target = float4(texcoord.xyz, 1);
	o.sv_coverage = t1;

	return o;
}
