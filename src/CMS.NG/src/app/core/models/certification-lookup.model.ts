/** Slim lookup projection of dbo.Certification, for the Course N-N multiselect. */
export interface CertificationLookup {
  pkid: number;
  title: string;
  partnerPkid: number;
}
