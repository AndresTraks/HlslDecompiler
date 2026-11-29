ps_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps | enable11_1DoubleExtensions
dcl_output o0.x
dcl_temps 1
dfma r0.xy, d(1.500000l, 0.000000l), d(2.000000l, 0.000000l), d(0.250000l, 0.000000l)
dtof o0.x, r0.xy
ret
